using System;
using System.Windows.Input;
using MI50FanControl.Hardware;
using MI50FanControl.Models;
using MI50FanControl.Services;

namespace MI50FanControl.ViewModels
{
    public class FanCardViewModel : ViewModelBase
    {
        private string _id = string.Empty;
        private string _identifier = string.Empty;
        private string _hardwareName = string.Empty;
        private string _sensorName = string.Empty;
        private string _customName = string.Empty;
        private float? _liveRpm;
        private float _currentPwm = 0;
        private bool _isCpuFan = false;
        private FanControlMode _mode = FanControlMode.BiosDefault;
        private float _fixedSpeedPercent = 50f;
        private float _minSafePwm = 20f;
        private float _maxSafePwm = 100f;
        private bool _hasControl = true;



        public bool IsCpuFan
        {
            get => _isCpuFan;
            set
            {
                if (SetProperty(ref _isCpuFan, value))
                {
                    if (value && _mode != FanControlMode.BiosDefault)
                    {
                        _mode = FanControlMode.BiosDefault;
                        OnPropertyChanged(nameof(Mode));
                    }
                    OnPropertyChanged(nameof(DisplayName));
                    OnPropertyChanged(nameof(SubtitleText));
                    OnPropertyChanged(nameof(BadgeText));
                    OnPropertyChanged(nameof(IsBiosDefaultMode));
                    OnPropertyChanged(nameof(CurrentPwmText));
                }
            }
        }

        public string BadgeText => IsCpuFan
            ? LocalizationService.Instance.Get("CpuFanBadge", "🛡️ Quạt CPU (Mặc Định BIOS)")
            : IsBiosDefaultMode ? LocalizationService.T("ModeBios") : LocalizationService.Instance.Get("GpuFanBadge", "🌀 Quạt GPU (Điều Tốc)");

        public bool IsBiosDefaultMode => Mode == FanControlMode.BiosDefault || IsCpuFan;

        public string Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        public string Identifier
        {
            get => _identifier;
            set => SetProperty(ref _identifier, value);
        }

        public string HardwareName
        {
            get => _hardwareName;
            set => SetProperty(ref _hardwareName, value);
        }

        public string SensorName
        {
            get => _sensorName;
            set => SetProperty(ref _sensorName, value);
        }

        private int _index = 0;

        public int Index
        {
            get => _index;
            set
            {
                if (SetProperty(ref _index, value))
                {
                    OnPropertyChanged(nameof(LocalizedSensorName));
                    OnPropertyChanged(nameof(DisplayName));
                    OnPropertyChanged(nameof(SubtitleText));
                }
            }
        }

        public string LocalizedSensorName
        {
            get
            {
                string prefix = LocalizationService.Instance.Get("FanHeaderPrefix", "Cổng Quạt");
                return $"{prefix} #{_index + 1}";
            }
        }

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(CustomName))
                    return CustomName.Trim();

                return IsCpuFan
                    ? $"{LocalizedSensorName} ({LocalizationService.Instance["CpuHeader"]})"
                    : string.IsNullOrWhiteSpace(SensorName) ? LocalizedSensorName : SensorName;
            }
        }

        public string SubtitleText => !string.IsNullOrWhiteSpace(CustomName) ? LocalizedSensorName : HardwareName;

        public FanCardViewModel()
        {
            LocalizationService.Instance.LanguageChanged += LanguageChanged;
        }

        internal void Detach() => LocalizationService.Instance.LanguageChanged -= LanguageChanged;
        private void LanguageChanged(object? sender, EventArgs args)
        {
                OnPropertyChanged(nameof(StateText));
                OnPropertyChanged(nameof(LocalizedSensorName));
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(SubtitleText));
                OnPropertyChanged(nameof(BadgeText));
                OnPropertyChanged(nameof(CurrentPwmText));
        }

        public string CustomName
        {
            get => _customName;
            set
            {
                if (SetProperty(ref _customName, value))
                {
                    OnPropertyChanged(nameof(DisplayName));
                    OnPropertyChanged(nameof(SubtitleText));
                }
            }
        }

        public float? LiveRpm
        {
            get => _liveRpm;
            set
            {
                if (SetProperty(ref _liveRpm, value))
                {
                    OnPropertyChanged(nameof(LiveRpmText));
                }
            }
        }

        public string LiveRpmText => _liveRpm.HasValue ? $"{_liveRpm:F0} RPM" : "—";
        public FanState State { get; private set; }
        public bool HasRpmHistory { get; private set; }
        public bool IsStalled => State == FanState.Stall;
        public string StateText => LocalizationService.T("Rpm" + State);
        public bool ShouldShow(bool showAll) => showAll || HasRpmHistory || !IsBiosDefaultMode;

        public float CurrentPwm
        {
            get => _currentPwm;
            set
            {
                if (SetProperty(ref _currentPwm, value))
                {
                    OnPropertyChanged(nameof(CurrentPwmText));
                }
            }
        }

        public string CurrentPwmText
        {
            get
            {
                if (IsBiosDefaultMode)
                {
                    return LocalizationService.Instance.Get("BiosDefaultPwm", "BIOS (Tự động)");
                }
                return $"{_currentPwm:F0}%";
            }
        }

        public FanControlMode Mode
        {
            get => _mode;
            set
            {
                if (SetProperty(ref _mode, IsCpuFan ? FanControlMode.BiosDefault : value))
                {
                    OnPropertyChanged(nameof(BadgeText));
                    OnPropertyChanged(nameof(IsBiosDefaultMode));
                    OnPropertyChanged(nameof(CurrentPwmText));
                }
            }
        }

        public float FixedSpeedPercent
        {
            get => _fixedSpeedPercent;
            set => SetProperty(ref _fixedSpeedPercent, value);
        }

        public float MinSafePwm
        {
            get => _minSafePwm;
            set => SetProperty(ref _minSafePwm, value);
        }

        public float MaxSafePwm
        {
            get => _maxSafePwm;
            set => SetProperty(ref _maxSafePwm, value);
        }

        public bool HasControl
        {
            get => _hasControl;
            set => SetProperty(ref _hasControl, value);
        }

        public void UpdateFromHardware(HardwareFanItem item)
        {
            Index = item.Index;
            HardwareName = item.HardwareName;
            LiveRpm = item.LiveRpm;
            HasRpmHistory = item.HasRpmHistory;
            if (State != item.State)
            {
                State = item.State;
                OnPropertyChanged(nameof(State));
                OnPropertyChanged(nameof(StateText));
                OnPropertyChanged(nameof(IsStalled));
            }
            CurrentPwm = item.CurrentPwmPercent;
            HasControl = item.HasControl;
            // Giữ nguyên thiết lập IsCpuFan do người dùng/hệ thống quản lý, không ghi đè tự động
            OnPropertyChanged(nameof(CurrentPwmText));
            OnPropertyChanged(nameof(IsBiosDefaultMode));
        }
    }
}
