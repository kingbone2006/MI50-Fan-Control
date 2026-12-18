using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MI50FanControl.Hardware;
using MI50FanControl.Models;

namespace MI50FanControl.Services
{
    public class FanTelemetryEventArgs : EventArgs
    {
        public AmdGpuTelemetryData GpuData { get; }
        public IReadOnlyList<HardwareFanItem> Fans { get; }
        public float TargetPwm { get; }
        public bool IsEmergencyOverheat { get; }
        public bool IsTest100Running { get; }
        public int Test100SecondsLeft { get; }

        public FanTelemetryEventArgs(AmdGpuTelemetryData gpuData, IReadOnlyList<HardwareFanItem> fans, float targetPwm, bool isEmergency, bool isTest100, int testSecLeft)
        {
            GpuData = gpuData;
            Fans = fans;
            TargetPwm = targetPwm;
            IsEmergencyOverheat = isEmergency;
            IsTest100Running = isTest100;
            Test100SecondsLeft = testSecLeft;
        }
    }

    public class FanControlEngine : IDisposable
    {
        private readonly SettingsService _settingsService;
        private readonly AmdGpuTelemetry _gpuTelemetry;
        private readonly SuperIoHardwareManager _superIoManager;

        private CancellationTokenSource? _cts;
        private Task? _monitoringTask;

        private float _filteredTemp = 0f;
        private float _referenceTemp = 0f;
        private float _currentPwm = 30f;
        private DateTime _lastCalculationTime = DateTime.UtcNow;
        private DateTime _cooldownHoldStartTime = DateTime.MinValue;

        private volatile bool _isTest100Running;
        private int _test100SecondsRemaining;
        private HardwareFanItem? _testFan;
        private float? _beforeRpm;
        private long _testEnds;
        private string _feedback = "";
        public string TestFeedback => _feedback;
        private readonly object _testGate = new();

        public event EventHandler<FanTelemetryEventArgs>? TelemetryUpdated;

        public SuperIoHardwareManager SuperIo => _superIoManager;
        public AmdGpuTelemetry GpuTelemetry => _gpuTelemetry;

        public FanControlEngine(SettingsService settingsService)
        {
            _settingsService = settingsService;
            _gpuTelemetry = new AmdGpuTelemetry();
            _superIoManager = new SuperIoHardwareManager();
        }

        public void Start()
        {
            LogService.Instance.Info("Engine", LocalizationService.T("EngineStart"));

            // 1. Initialize AMD GPU ADL Telemetry
            bool adlOk = _gpuTelemetry.Initialize();
            if (adlOk)
            {
                LogService.Instance.Success("Engine", LocalizationService.T("AdlConnected", _gpuTelemetry.GpuName));
            }
            else
            {
                LogService.Instance.Warn("Engine", LocalizationService.T("AdlMissing"));
            }

            // 2. Initialize Motherboard SuperIO Fan Controller
            bool superIoOk = _superIoManager.Initialize();
            if (superIoOk)
            {
                LogService.Instance.Success("Engine", LocalizationService.T("IoConnected", _superIoManager.MotherboardName));
            }
            else
            {
                LogService.Instance.Warn("Engine", LocalizationService.T("NoPwm"));
            }

            // 3. Start Control Loop
            _cts = new CancellationTokenSource();
            _monitoringTask = Task.Run(() => MonitoringLoopAsync(_cts.Token));
            LogService.Instance.Success("Engine", LocalizationService.T("EngineReady"));
        }

        public void Stop()
        {
            _cts?.Cancel();
            try
            {
                _monitoringTask?.Wait(2000);
            }
            catch { }

            _gpuTelemetry.Dispose();
            _superIoManager.Dispose();
            LogService.Instance.Info("Engine", LocalizationService.T("EngineStop"));
        }

        private HardwareFanItem? SelectedFan() => FanTarget.Resolve(_settingsService.Current.FanConfigs,
            _superIoManager.ActiveFans, 100f, true, false)?.Fan;

        public void TriggerTest100Percent(int durationSeconds = 5)
        {
            lock (_testGate)
            {
                if (_isTest100Running) return;
                _testFan = SelectedFan();
                if (_testFan == null)
                {
                    FinishTest(LocalizationService.T("SelectForTest"));
                    return;
                }
                _testEnds = 0;
                _test100SecondsRemaining = Math.Clamp(durationSeconds, 1, 30);
                _isTest100Running = true;
                _feedback = LocalizationService.T("TestStart") + _testFan.SensorName;
            }
        }

        private void FinishTest(string message)
        {
            _isTest100Running = false;
            _test100SecondsRemaining = 0;
            _testFan = null;
            _feedback = message;
            LogService.Instance.Hardware("Test 100%", message);
        }

        public void CancelTest100Percent()
        {
            lock (_testGate) FinishTest(LocalizationService.T("TestCancelled"));
        }

        private void ObserveTest()
        {
            lock (_testGate)
            {
                if (_testFan == null) return;
                if (_testFan != SelectedFan()) { FinishTest(LocalizationService.T("TestChanged")); return; }
                if (_testEnds == 0) return;
                long remaining = _testEnds - Environment.TickCount64;
                float? read = _testFan.LhmControlSensor?.Value;
                string pwm = read.HasValue ? $"{read:F0}%" : "N/A";
                float? rpm = _testFan.LiveRpm;
                _feedback = $"{_testFan.SensorName} • {LocalizationService.T("TestRead")}: {pwm} • {_beforeRpm?.ToString("F0") ?? "—"} → {rpm?.ToString("F0") ?? "—"} RPM";
                if (remaining <= 0)
                {
                    string note = !(read >= 98) ? LocalizationService.T("TestUnconfirmed") :
                        !(rpm > 0) ? LocalizationService.T("TestNoRpm") : !_beforeRpm.HasValue ? LocalizationService.T("NoBaseline") : rpm < _beforeRpm * 1.05f ? LocalizationService.T("TestNoRise") : LocalizationService.T("TestRise");
                    FinishTest(_feedback + " • " + note);
                }
                else _test100SecondsRemaining = (int)Math.Ceiling(remaining / 1000d);
            }
        }

        private async Task MonitoringLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    // 1. Read AMD GPU Telemetry
                    var gpuData = _gpuTelemetry.ReadTelemetry();

                    // 2. Read Motherboard Fans Telemetry
                    _superIoManager.UpdateTelemetry();

                    // 3. Determine Control Temperature
                    float currentTemp;
                    if (_settingsService.Current.SelectedSensor == GpuSensorSource.GpuHotSpot && gpuData.MemoryTemperature > 0)
                    {
                        currentTemp = Math.Max(gpuData.CoreTemperature, gpuData.MemoryTemperature);
                    }
                    else
                    {
                        currentTemp = gpuData.CoreTemperature > 0 ? gpuData.CoreTemperature : gpuData.MemoryTemperature;
                    }

                    ObserveTest();

                    // 5. Calculate Target Fan Speed (Continuous slew-rate & hysteresis)
                    float appliedPwm;
                    bool isEmergency = false;

                    if (_settingsService.Current.EmergencyProtectionEnabled && currentTemp >= _settingsService.Current.EmergencyTempThreshold)
                    {
                        appliedPwm = 100f;
                        isEmergency = true;
                        LogService.Instance.Warn("Safety", LocalizationService.T("OverheatLog", currentTemp, _settingsService.Current.EmergencyTempThreshold));
                    }
                    else if (_settingsService.Current.GlobalManualOverride)
                    {
                        appliedPwm = _settingsService.Current.GlobalManualSpeedPercent;
                    }
                    else
                    {
                        var activeProfile = _settingsService.Current.CurveProfiles
                            .FirstOrDefault(p => p.Id == _settingsService.Current.ActiveCurveProfileId)
                            ?? _settingsService.Current.CurveProfiles.FirstOrDefault();

                        appliedPwm = ApplyHysteresisAndSmoothing(activeProfile, currentTemp);
                    }

                    // 6. Dispatch PWM to Hardware
                    appliedPwm = DispatchSpeedToHardware(appliedPwm, isEmergency);

                    // 7. Fire Telemetry Event
                    TelemetryUpdated?.Invoke(this, new FanTelemetryEventArgs(
                        gpuData,
                        _superIoManager.ActiveFans,
                        appliedPwm,
                        isEmergency,
                        _isTest100Running,
                        _test100SecondsRemaining));
                }
                catch (Exception ex)
                {
                    lock (_testGate) FinishTest(LocalizationService.T("TestError") + ex.Message);
                    TelemetryUpdated?.Invoke(this, new FanTelemetryEventArgs(new AmdGpuTelemetryData(), _superIoManager.ActiveFans, 0, false, false, 0));
                    LogService.Instance.Error("Engine Loop", LocalizationService.T("LoopError", ex.Message));
                }

                int delayMs = Math.Clamp(_settingsService.Current.PollingIntervalMs, 200, 2000);
                if (_isTest100Running) delayMs = 250;
                await Task.Delay(delayMs, token);
            }
        }

        private float ApplyHysteresisAndSmoothing(FanCurveProfile? activeProfile, float rawTemp)
        {
            if (activeProfile == null) return 45f;

            if (_settingsService.Current.GlobalManualOverride) return _settingsService.Current.GlobalManualSpeedPercent;

            DateTime now = DateTime.UtcNow;
            float dt = (float)(now - _lastCalculationTime).TotalSeconds;
            _lastCalculationTime = now;
            if (dt <= 0f || dt > 3f) dt = 0.5f;

            if (rawTemp <= 0f) rawTemp = 40f;

            // 1. Initial State Setup
            if (_filteredTemp <= 0f)
            {
                _filteredTemp = rawTemp;
                _referenceTemp = rawTemp;
                _currentPwm = activeProfile.CalculateFanSpeed(rawTemp);
                return (float)Math.Round(_currentPwm);
            }

            // 2. Exponential Moving Average (EMA) Sensor Filter
            // Time constant Tau = 3.0s smoothly dampens 1-2 degree sensor jitter
            float tau = 3.0f;
            float alpha = dt / (tau + dt);
            _filteredTemp = _filteredTemp + alpha * (rawTemp - _filteredTemp);

            // 3. Intelligent Asymmetric Temperature Hysteresis
            float hysteresis = Math.Max(0.5f, _settingsService.Current.HysteresisDegrees);

            if (_filteredTemp > _referenceTemp)
            {
                // Heating up: follow temperature upwards smoothly to react before overheating
                _referenceTemp = _filteredTemp;
                _cooldownHoldStartTime = DateTime.MinValue;
            }
            else if (_filteredTemp < _referenceTemp - hysteresis)
            {
                // Cooling down: Require sustained lower temperature before lowering reference temp
                if (_cooldownHoldStartTime == DateTime.MinValue)
                {
                    _cooldownHoldStartTime = now;
                }

                // Hold fan speed for 3.5 seconds to eliminate hunting / wave oscillation
                if ((now - _cooldownHoldStartTime).TotalSeconds >= 3.5)
                {
                    // Smoothly glide reference temperature downwards (max 1.5°C/s)
                    float maxDrop = 1.5f * dt;
                    float targetRef = _filteredTemp + (hysteresis * 0.4f);
                    if (_referenceTemp > targetRef)
                    {
                        _referenceTemp = Math.Max(targetRef, _referenceTemp - maxDrop);
                    }
                }
            }
            else
            {
                // Inside deadband: reset cooldown timer, hold reference temperature constant!
                _cooldownHoldStartTime = DateTime.MinValue;
            }

            // 4. Calculate target PWM from the stabilized reference temperature
            float targetPwm = activeProfile.CalculateFanSpeed(_referenceTemp);
            targetPwm = Math.Clamp(targetPwm, 0f, 100f);

            // 5. Dynamic Slew-Rate Limiting (Ramping)
            float smoothingRate = Math.Max(1.0f, _settingsService.Current.SmoothingRatePercentPerSec); // % per second

            if (targetPwm > _currentPwm)
            {
                // Ramping UP: Responsive and smooth (e.g. 10-15%/s)
                float upRate = Math.Max(smoothingRate, 10.0f);
                float maxUpStep = upRate * dt;
                _currentPwm = Math.Min(targetPwm, _currentPwm + maxUpStep);
            }
            else if (targetPwm < _currentPwm)
            {
                // Ramping DOWN: Quiet and gentle (e.g. 3-6%/s)
                float downRate = Math.Max(2.0f, smoothingRate * 0.6f);
                float maxDownStep = downRate * dt;
                _currentPwm = Math.Max(targetPwm, _currentPwm - maxDownStep);
            }

            _currentPwm = Math.Clamp(_currentPwm, 0f, 100f);
            return (float)Math.Round(_currentPwm);
        }

        private float DispatchSpeedToHardware(float globalPwm, bool isEmergency)
        {
            var settings = _settingsService.Current;
            lock (_testGate)
            {
                var configs = settings.FanConfigs;
                if (_testFan != null && FanTarget.Resolve(configs, _superIoManager.ActiveFans, 100, true, false)?.Fan != _testFan)
                    FinishTest(LocalizationService.T("TestChanged"));
                var result = _superIoManager.Apply(configs, globalPwm, _isTest100Running || isEmergency, settings.GlobalManualOverride);
                if (_testFan != null && _testEnds == 0)
                {
                    _beforeRpm = _testFan.LiveRpm;
                    _testEnds = Environment.TickCount64 + _test100SecondsRemaining * 1000L;
                    LogService.Instance.Hardware("Test 100%", $"{_testFan.Identifier}: {_beforeRpm?.ToString("F0") ?? "—"} RPM → PWM {result:F0}%");
                }
                return result;
            }
        }

        public void ReleaseGpuFan()
        {
            _settingsService.Current.FanConfigs = new();
            _settingsService.Save();
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
