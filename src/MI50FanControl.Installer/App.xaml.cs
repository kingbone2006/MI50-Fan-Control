using System.Windows;

namespace MI50FanControl.Installer;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            bool en = e.Args.Contains("--lang=en") || (!e.Args.Contains("--lang=vi") && Setup.SavedEnglish());
            Setup.English = en;
            if (e.Args.Contains("--uninstall"))
            {
                var result = System.Windows.MessageBox.Show(
                    (en ? "Uninstall MI50 Fan Control? Shared PawnIO will be kept.\nYes: Remove app, settings, curves and logs.\nNo: Remove app only.\nCancel: Keep the app." : "Gỡ MI50 Fan Control? PawnIO dùng chung sẽ được giữ lại.\nYes: Gỡ sạch, xóa cả cấu hình, đường cong và nhật ký.\nNo: Gỡ nhưng giữ dữ liệu.\nCancel: Không gỡ."),
                    "MI50 Fan Control", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel);
                if (result != MessageBoxResult.Cancel)
                {
                    bool reboot = Setup.Uninstall(result == MessageBoxResult.Yes);
                    string note = reboot ? (en ? "Restart to remove the remaining uninstaller.\n\n" : "Khởi động lại để dọn nốt tệp gỡ cài đặt.\n\n") : "";
                    if (System.Windows.MessageBox.Show(note + (en ? "MI50 Fan Control was removed. Thanks for trying it! Would you like to share feedback on Google Forms?" : "Đã gỡ MI50 Fan Control. Cảm ơn bạn đã dùng thử! Bạn có muốn chia sẻ điều mình có thể cải thiện qua Google Forms không?"),
                        "MI50 Fan Control", MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.No) == MessageBoxResult.Yes)
                    {
                        const string survey = "https://docs.google.com/forms/d/e/1FAIpQLSdjn-0vCdHDmaut9OUKs5SvGZzBqGcFhRKIyYt14Rw7GLlqnA/viewform?usp=publish-editor";
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(survey) { UseShellExecute = true }); }
                        catch { System.Windows.MessageBox.Show(survey, "Google Forms"); }
                    }
                }
                Shutdown();
                return;
            }
            Setup.WaitForUpdater(e.Args);
            var window = new MainWindow();
            if (e.Args.Contains("--clean-update"))
            {
                if (string.Equals(Environment.ProcessPath, System.IO.Path.Combine(Setup.Root, "MI50Setup.exe"), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Run the downloaded setup, not the installed uninstaller.");
                if (System.Windows.MessageBox.Show((en ? "Remove the old app, settings, curves and logs now? Select the GPU fan again after installation. Cancelling setup afterwards will not restore the old version." : "Gỡ bản cũ và xóa cấu hình, đường cong, nhật ký trước khi cài mới? Bạn phải chọn lại cổng quạt GPU. Nếu hủy cài sau bước này, bản cũ không được khôi phục."),
                    en ? "MI50 Fan Control — Clean install" : "MI50 Fan Control — Cài đặt sạch", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                {
                    Shutdown();
                    return;
                }
                // Run from the new verified payload, never from the installation directory.
                var probe = System.IO.Directory.CreateTempSubdirectory("MI50-check-");
                try { Setup.Extract(probe.FullName); }
                finally { probe.Delete(true); }
                Setup.Uninstall(true);
            }
            window.Show();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "MI50 Setup");
            Shutdown(1);
        }
    }
}
