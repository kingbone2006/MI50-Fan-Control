using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace MI50FanControl.Installer
{
    public partial class MainWindow : Window
    {
        private bool _isVietnamese = true;
        private bool _isInitialized = false;

        public MainWindow()
        {
            InitializeComponent();
            _isInitialized = true;

            // Check command line arguments for language
            var args = Environment.GetCommandLineArgs();
            if (Setup.English || args.Any(a => a.Equals("--lang=en", StringComparison.OrdinalIgnoreCase) || a.Equals("--lang en", StringComparison.OrdinalIgnoreCase) || a.Equals("-en", StringComparison.OrdinalIgnoreCase)))
            {
                _isVietnamese = false;
                LangEnRadio.IsChecked = true;
                LangViRadio.IsChecked = false;
            }
            else
            {
                _isVietnamese = true;
                LangViRadio.IsChecked = true;
                LangEnRadio.IsChecked = false;
            }

            Setup.English = !_isVietnamese;
            // Safely load images from embedded resources
            LoadEmbeddedImages();

            InstallPathBox.Text = Setup.Root;
            Closing += (_, e) => e.Cancel = Step2Panel.IsVisible;
            // Initialize Language and Prerequisites check
            ApplyLanguage();
            CheckPrerequisites();
        }

        private void LoadEmbeddedImages()
        {
            try
            {
                var appIco = LoadBitmapFromResource("app.ico");
                if (appIco != null)
                {
                    Icon = appIco;
                    AppLogoImage.Source = appIco;
                }

            }
            catch { }
        }

        private static BitmapImage? LoadBitmapFromResource(string resourceSuffix)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase));
                if (name != null)
                {
                    using var stream = asm.GetManifestResourceStream(name);
                    if (stream != null)
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.StreamSource = stream;
                        bmp.EndInit();
                        bmp.Freeze();
                        return bmp;
                    }
                }
            }
            catch { }

            return null;
        }

        private void LangRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized || LangViRadio == null) return;
            _isVietnamese = sender == LangViRadio;
            Setup.English = !_isVietnamese;
            ApplyLanguage();
            CheckPrerequisites();
        }

        private void ApplyLanguage()
        {
            if (!_isInitialized || HeaderTitleText == null) return;

            if (_isVietnamese)
            {
                Title = "Cài Đặt MI50 Fan Control";
                HeaderTitleText.Text = "Cài Đặt MI50 Fan Control";
                HeaderSubtitleText.Text = "Tác giả: Vũ Quốc Hải";

                InstallPathLabel.Text = "Thư mục cài đặt phần mềm:";
                OptionsLabel.Text = "Tùy chọn bổ sung:";
                DesktopShortcutCheck.Content = "Tạo biểu tượng lối tắt ngoài màn hình (Desktop Shortcut)";

                CancelBtn.Content = "Hủy Bỏ";
                InstallBtn.Content = "Cài đặt ngay";

                ProgressStatusText.Text = "Đang giải nén và cài đặt các tập tin hệ thống...";



                ThankYouTitleText.Text = "🎉 Cảm Ơn Bạn Rất Nhiều!";
                ThankYouDescText.Text = "Sự đồng hành và ủng hộ của bạn là nguồn động lực to lớn giúp tác giả tiếp tục phát triển & tối ưu MI50 Fan Control ngày một hoàn thiện hơn! ❤️";
                LaunchAppCheck.Content = "Khởi chạy AMD MI50 Fan Control ngay bây giờ";
                FinishBtn.Content = "Hoàn tất";
            }
            else
            {
                Title = "MI50 Fan Control Setup";
                HeaderTitleText.Text = "MI50 Fan Control Setup";
                HeaderSubtitleText.Text = "Author: Vu Quoc Hai";

                InstallPathLabel.Text = "Installation Directory:";
                OptionsLabel.Text = "Additional Options:";
                DesktopShortcutCheck.Content = "Create a Desktop shortcut";

                CancelBtn.Content = "Cancel";
                InstallBtn.Content = "Install Now";

                ProgressStatusText.Text = "Extracting files and configuring system services...";



                ThankYouTitleText.Text = "🎉 Thank You Very Much!";
                ThankYouDescText.Text = "Your support is a huge motivation to keep improving and maintaining the MI50 Fan Control project! ❤️";
                LaunchAppCheck.Content = "Launch AMD MI50 Fan Control now";
                FinishBtn.Content = "Finish";
            }
        }

        private void CheckPrerequisites()
        {
            PrereqTitle.Text = "Offline • .NET 8 x64 + PawnIO 2.2.0";
            PrereqSubtext.Text = _isVietnamese ? "Tự cài driver nếu thiếu hoặc dưới 2.0. Không cần Internet." : "Installs the driver if missing or older than 2.0. No Internet needed.";
            StartWithWindowsHint.Text = _isVietnamese ? "Bạn có thể bật khởi động cùng Windows trong Cài đặt." : "Auto-start is available in Settings.";
            ProgressSubText.Text = _isVietnamese ? "Đang kiểm tra và cài PawnIO nếu cần..." : "Checking PawnIO and installing if required...";
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void InstallBtn_Click(object sender, RoutedEventArgs e)
        {
            LangViRadio.IsEnabled = LangEnRadio.IsEnabled = false;
            Step1Panel.Visibility = Visibility.Collapsed;
            Step2Panel.Visibility = Visibility.Visible;
            CancelBtn.IsEnabled = false;
            InstallBtn.Visibility = Visibility.Collapsed;

            bool desktopShortcut = DesktopShortcutCheck.IsChecked == true;

            try
            {
                var result = await Task.Run(() => Setup.Install(desktopShortcut));
                Step2Panel.Visibility = Visibility.Collapsed;
                ShowThankYouScreen();
                bool reboot = result == PawnIoInstallResult.RestartRequired;
                ThankYouTitleText.Text = _isVietnamese ? "Đã cài MI50 Fan Control 4.0.7" : "MI50 Fan Control 4.0.7 installed";
                ThankYouDescText.Text = reboot
                    ? (_isVietnamese ? "Hãy khởi động lại Windows để nạp PawnIO trước khi mở ứng dụng." : "Restart Windows before launching MI50 to load PawnIO.")
                    : (_isVietnamese ? "PawnIO đã sẵn sàng. Chọn đúng cổng quạt GPU trong Quản lý quạt và bấm Lưu." : "PawnIO ready. Select the GPU header in Fan Manager and save.");
                if (reboot)
                {
                    LaunchAppCheck.IsChecked = LaunchAppCheck.IsEnabled = false;
                    FinishBtn.Content = _isVietnamese ? "Hoàn tất" : "Finish";
                    Environment.ExitCode = 3010;
                }
            }
            catch (Exception ex)
            {
                LangViRadio.IsEnabled = LangEnRadio.IsEnabled = true;
                Step2Panel.Visibility = Visibility.Collapsed;
                Step1Panel.Visibility = Visibility.Visible;
                CancelBtn.IsEnabled = true;
                InstallBtn.Visibility = Visibility.Visible;

                string msg = _isVietnamese ? $"Cài đặt thất bại:\n{ex.Message}" : $"Installation failed:\n{ex.Message}";
                System.Windows.MessageBox.Show(msg, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowThankYouScreen()
        {
            ThankYouPanel.Visibility = Visibility.Visible;
            CancelBtn.Visibility = Visibility.Collapsed;
            FinishBtn.Visibility = Visibility.Visible;
        }

        private void FinishBtn_Click(object sender, RoutedEventArgs e)
        {
            if (LaunchAppCheck.IsChecked == true)
            {
                string mainExe = Path.Combine(Setup.Root, "MI50FanControl.exe");
                if (File.Exists(mainExe))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = mainExe,
                            WorkingDirectory = Setup.Root,
                            UseShellExecute = true,
                            Verb = "runas"
                        });
                    }
                    catch { }
                }
            }
            Close();
        }
    }
}