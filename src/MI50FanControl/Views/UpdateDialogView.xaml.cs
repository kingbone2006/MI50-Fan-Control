using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using MI50FanControl.Services;

namespace MI50FanControl.Views
{
    public partial class UpdateDialogView : Window
    {
        private readonly UpdateInfo _updateInfo;
        private readonly SettingsService _settingsService;
        private readonly UpdateService _updateService;

        public UpdateDialogView(UpdateInfo updateInfo, SettingsService settingsService, UpdateService updateService)
        {
            InitializeComponent();
            _updateInfo = updateInfo;
            _settingsService = settingsService;
            _updateService = updateService;

            bool vi = LocalizationService.Instance.CurrentLanguage == "vi";
            CurrentLabel.Text = vi ? "Phiên bản hiện tại: " : "Current: ";
            LatestLabel.Text = vi ? "➔ Mới nhất: " : "➔ Latest: ";
            CurrentVersionText.Text = UpdateService.CurrentVersionDisplay;
            NewVersionText.Text = string.IsNullOrEmpty(_updateInfo.LatestVersion) ? _updateInfo.Title : _updateInfo.LatestVersion;
            ChangelogBox.Text = string.IsNullOrWhiteSpace(_updateInfo.Changelog) ? LocalizationService.Instance["NoNotes"] : _updateInfo.Changelog;
            DisableAutoCheck.IsChecked = !_settingsService.Current.AutoCheckUpdates;
        }

        private void IgnoreBtn_Click(object sender, RoutedEventArgs e)
        {
            SaveSettings();
            Close();
        }

        private async void UpdateNowBtn_Click(object sender, RoutedEventArgs e)
        {
            bool clean = CleanInstall.IsChecked == true;
            bool vi = LocalizationService.Instance.CurrentLanguage == "vi";
            DownloadProgressPanel.Visibility = Visibility.Visible;
            UpdateNowBtn.IsEnabled = IgnoreBtn.IsEnabled = CleanInstall.IsEnabled = false;
            DownloadStatusText.Text = vi ? "Đang tải và xác minh SHA-256…" : "Downloading and checking SHA-256…";
            string? path = null;
            bool started = false;
            try
            {
                var progress = new Progress<int>(percent =>
                {
                    DownloadProgressBar.Value = percent;
                    DownloadPercentText.Text = $"{percent}%";
                });
                path = await _updateService.DownloadInstallerAsync(_updateInfo, progress);
                if (!IsVisible) return;
                if (path == null) throw new InvalidDataException("Missing or invalid GitHub release asset / SHA-256");
                using var locked = File.OpenRead(path);
                if (!UpdateService.IsVerified(locked, _updateInfo)) throw new InvalidDataException("SHA-256 mismatch");
                var actual = FileVersionInfo.GetVersionInfo(path);
                var version = Version.Parse(_updateInfo.LatestVersion.TrimStart('v'));
                if (actual.FileMajorPart != version.Major || actual.FileMinorPart != version.Minor || actual.FileBuildPart != version.Build)
                    throw new InvalidDataException("Setup version mismatch");
                var launch = new ProcessStartInfo(path) { UseShellExecute = true, Verb = "runas" };
                launch.ArgumentList.Add("--wait-pid");
                launch.ArgumentList.Add(Environment.ProcessId.ToString());
                if (clean) launch.ArgumentList.Add("--clean-update");
                launch.ArgumentList.Add(vi ? "--lang=vi" : "--lang=en");
                using var child = Process.Start(launch) ?? throw new IOException("Cannot start setup");
                started = true;
                SaveSettings();
                ((MainWindow)System.Windows.Application.Current.MainWindow).ExitApplication();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("UpdateDialog", ex.Message);
                System.Windows.MessageBox.Show((vi ? "Không thể cập nhật. Không gỡ bản hiện tại.\n" : "Update failed. The installed version was not removed.\n") + ex.Message, "MI50 Fan Control");
            }
            finally
            {
                if (!started && path != null) try { File.Delete(path); } catch { }
                DownloadProgressPanel.Visibility = Visibility.Collapsed;
                UpdateNowBtn.IsEnabled = IgnoreBtn.IsEnabled = CleanInstall.IsEnabled = true;
            }
        }

        private void SaveSettings()
        {
            if (DisableAutoCheck.IsChecked == true)
            {
                _settingsService.Current.AutoCheckUpdates = false;
                _settingsService.Save();
            }
            else if (_settingsService.Current.AutoCheckUpdates == false && DisableAutoCheck.IsChecked == false)
            {
                _settingsService.Current.AutoCheckUpdates = true;
                _settingsService.Save();
            }
        }
    }
}
