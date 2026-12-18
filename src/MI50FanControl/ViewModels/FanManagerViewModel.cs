using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using MI50FanControl.Hardware;
using MI50FanControl.Models;
using MI50FanControl.Services;

namespace MI50FanControl.ViewModels
{
    public class FanManagerViewModel : ViewModelBase
    {
        private readonly SettingsService _settingsService;
        private readonly SuperIoHardwareManager _superIo;
        private readonly LocalizationService _loc;

        private FanCardViewModel? _selectedFan;

        public ObservableCollection<FanCardViewModel> Fans { get; } = new();

        private bool _showAll;
        public bool ShowAll
        {
            get => _showAll;
            set { if (SetProperty(ref _showAll, value)) RefreshVisible(); }
        }
        public ObservableCollection<FanCardViewModel> VisibleFans { get; } = new();
        public string Summary => LocalizationService.T("FanSummary", Fans.Count,
            Fans.Count(f => f.State == FanState.Running), Fans.Count(f => !f.HasRpmHistory));

        private void RefreshVisible()
        {
            int index = 0;
            foreach (var card in Fans)
            {
                if (!card.ShouldShow(ShowAll)) { VisibleFans.Remove(card); continue; }
                if (index >= VisibleFans.Count || VisibleFans[index] != card) VisibleFans.Insert(index, card);
                index++;
            }
            OnPropertyChanged(nameof(Summary));
        }

        public FanCardViewModel? SelectedFan
        {
            get => _selectedFan;
            set => SetProperty(ref _selectedFan, value);
        }

        public ICommand SaveSettingsCommand { get; }

        public FanManagerViewModel(SettingsService settingsService, SuperIoHardwareManager superIo, LocalizationService loc)
        {
            _settingsService = settingsService;
            _superIo = superIo;
            _loc = loc;

            SaveSettingsCommand = new RelayCommand(SaveFanConfigurations);
            RefreshFans();
        }

        public void RefreshFans()
        {
            foreach (var old in Fans) old.Detach();
            VisibleFans.Clear();
            Fans.Clear();
            foreach (var hwFan in _superIo.ActiveFans)
            {
                var cfg = _settingsService.Current.FanConfigs.FirstOrDefault(c => c.FanIdentifier == hwFan.Identifier);
                bool isCpu = hwFan.IsCpuFan;
                string defaultCustomName = hwFan.SensorName;
                var mode = hwFan.HasControl && cfg != null ? cfg.Mode : FanControlMode.BiosDefault;

                var card = new FanCardViewModel
                {
                    Id = hwFan.Id,
                    Identifier = hwFan.Identifier,
                    HardwareName = hwFan.HardwareName,
                    SensorName = hwFan.SensorName,
                    IsCpuFan = isCpu,
                    CustomName = cfg?.CustomName ?? defaultCustomName,
                    Mode = mode,
                    MinSafePwm = cfg?.MinSafePwmPercent ?? 20f,
                    MaxSafePwm = cfg?.MaxSafePwmPercent ?? 100f,
                    FixedSpeedPercent = cfg?.FixedSpeedPercent ?? 50f
                };
                card.UpdateFromHardware(hwFan);
                card.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName != nameof(card.Mode) || card.Mode == FanControlMode.BiosDefault) return;
                    foreach (var other in Fans.Where(f => f != card)) other.Mode = FanControlMode.BiosDefault;
                };
                Fans.Add(card);
            }

            RefreshVisible();
            SelectedFan = VisibleFans.FirstOrDefault();
        }

        public void UpdateHardwareState(IReadOnlyList<HardwareFanItem> activeFans)
        {
            foreach (var hwFan in activeFans)
            {
                var existing = Fans.FirstOrDefault(f => f.Identifier == hwFan.Identifier);
                if (existing != null)
                {
                    existing.UpdateFromHardware(hwFan);
                }
            }
            RefreshVisible();
        }

        public void SaveFanConfigurations()
        {
            if (Fans.Any(f => !f.IsBiosDefaultMode && f.MinSafePwm > f.MaxSafePwm))
            {
                System.Windows.MessageBox.Show(_loc["MinPwmError"]);
                return;
            }
            // Publish one complete snapshot to the monitoring thread.
            _settingsService.Current.FanConfigs = Fans.Select(fan => new FanConfig
            {
                FanIdentifier = fan.Identifier, CustomName = fan.CustomName,
                Mode = fan.HasControl && !fan.IsCpuFan ? fan.Mode : FanControlMode.BiosDefault,
                IsCpuFan = fan.IsCpuFan, MinSafePwmPercent = fan.MinSafePwm,
                MaxSafePwmPercent = fan.MaxSafePwm, FixedSpeedPercent = fan.FixedSpeedPercent
            }).ToList();
            _settingsService.Save();

            LogService.Instance.Success("Fan Manager", LocalizationService.T("FanSaved"));
        }
    }
}
