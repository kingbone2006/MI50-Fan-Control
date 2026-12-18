using MI50FanControl.Models;
using LibreHardwareMonitor.Hardware;
using MI50FanControl.Services;

namespace MI50FanControl.Hardware
{
    public class HardwareFanItem
    {
        public string Id { get; set; } = string.Empty;
        public string HardwareName { get; set; } = string.Empty;
        public string SensorName { get; set; } = string.Empty;
        public string Identifier { get; set; } = string.Empty;
        public int Index { get; set; }
        internal FanActivity Activity { get; } = new();
        public float? LiveRpm => Activity.Rpm;
        public FanState State => Activity.State;
        public bool HasRpmHistory => Activity.Confirmed;
        public float CurrentPwmPercent { get; set; } = 0;
        public bool HasControl { get; set; } = true;
        public bool IsCpuFan { get; set; } = false;
        public string FanRole { get; set; } = "Fan";
        public int DirectChannelIndex { get; set; } = -1;
        internal ISensor? LhmFanSensor { get; set; }
        internal ISensor? LhmControlSensor { get; set; }
    }

    // Only the motherboard SuperIO backend of LibreHardwareMonitor (PawnIO).
    public sealed class SuperIoHardwareManager : IDisposable
    {
        private readonly Computer _computer = new() { IsMotherboardEnabled = true };
        private readonly List<IHardware> _chips = new();
        private readonly List<HardwareFanItem> _fans = new();
        private readonly object _gate = new();
        private IControl? _owned;
        private HardwareFanItem? _commandedFan;
        private bool _disposed;
        public string MotherboardName { get; private set; } = string.Empty;
        public string SuperIoChipName { get; private set; } = string.Empty;
        public IReadOnlyList<HardwareFanItem> ActiveFans => _fans;

        public bool Initialize()
        {
            try
            {
                MotherboardName = HardwareNames.ReadBoard();
                _computer.Open();
                foreach (var board in _computer.Hardware.Where(h => h.HardwareType == HardwareType.Motherboard))
                {
                    if (MotherboardName.Length == 0) MotherboardName = HardwareNames.Clean(board.Name);
                    foreach (var chip in board.SubHardware.Where(h => h.HardwareType == HardwareType.SuperIO))
                    {
                        chip.Update();
                        _chips.Add(chip);
                        var sensors = chip.Sensors;
                        foreach (var pwm in sensors.Where(s => s.SensorType == SensorType.Control && s.Control != null))
                        {
                            // RPM is optional. Never use its position in a filtered list to address PWM.
                            var rpm = sensors.FirstOrDefault(s => s.SensorType == SensorType.Fan && s.Index == pwm.Index);
                            string label = pwm.Name == rpm?.Name || rpm == null ? pwm.Name : $"{pwm.Name} / {rpm.Name}";
                            bool cpu = label.Contains("CPU", StringComparison.OrdinalIgnoreCase);
                            bool protect = cpu || label.Contains("PUMP", StringComparison.OrdinalIgnoreCase);
                            string id = $"PawnIO:{board.Name}:{chip.Name}:{pwm.Identifier}";
                            _fans.Add(new HardwareFanItem
                            {
                                Id = id, Identifier = id, HardwareName = chip.Name, Index = pwm.Index,
                                SensorName = $"{label} [{pwm.Identifier}]", IsCpuFan = cpu,
                                HasControl = !protect, LhmFanSensor = rpm, LhmControlSensor = pwm
                            });
                        }
                    }
                }
                SuperIoChipName = HardwareNames.JoinNames(_chips.Select(c => c.Name));
                foreach (var group in _fans.GroupBy(f => f.Identifier).Where(g => g.Count() > 1))
                    foreach (var fan in group) fan.HasControl = false;
                return _fans.Any(f => f.HasControl);
            }
            catch (Exception ex)
            {
                _fans.Clear();
                LogService.Instance.Error("PawnIO", ex.Message);
                return false;
            }
        }

        public void UpdateTelemetry()
        {
            lock (_gate)
            {
                if (_disposed) return;
                foreach (var chip in _chips) chip.Update();
                long now = Environment.TickCount64;
                foreach (var fan in _fans)
                {
                    // Some boards expose the tach sensor only after its first valid reading.
                    fan.LhmFanSensor ??= fan.LhmControlSensor?.Hardware.Sensors.FirstOrDefault(
                        s => s.SensorType == SensorType.Fan && s.Index == fan.Index);
                    var previous = fan.State;
                    fan.Activity.Sample(fan.LhmFanSensor?.Value, fan.LhmFanSensor != null,
                        fan == _commandedFan ? fan.CurrentPwmPercent : null, now);
                    if (previous != FanState.Stall && fan.State == FanState.Stall)
                        LogService.Instance.Warn("PWM", $"{fan.Identifier} ({fan.CurrentPwmPercent:F0}%): {LocalizationService.T("FanStallWarning")}");
                }
            }
        }

        internal float Apply(IReadOnlyList<FanConfig> configs, float pwm, bool boost, bool manual)
        {
            lock (_gate)
            {
                if (_disposed) return 0;
                var target = FanTarget.Resolve(configs, _fans, pwm, boost, manual);
                var control = target?.Fan.LhmControlSensor?.Control;
                if (_owned != control) Release();
                if (control == null || target == null) return 0;
                _owned = control;
                try
                {
                    control.SetSoftware(target.Value.Percent);
                    _commandedFan = target.Value.Fan;
                    return _commandedFan.CurrentPwmPercent = target.Value.Percent;
                }
                catch
                {
                    Release();
                    throw;
                }
            }
        }

        private void Release()
        {
            _owned?.SetDefault();
            _owned = null;
            _commandedFan?.Activity.Released();
            _commandedFan = null;
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed) return;
                _disposed = true;
                try { Release(); }
                catch (Exception ex) { LogService.Instance.Error("PawnIO", ex.Message); }
                finally { _computer.Close(); }
            }
        }
    }
}
