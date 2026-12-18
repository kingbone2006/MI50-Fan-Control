using System;
using System.Linq;
using System.Threading;
using System.Windows;
using WpfApplication = System.Windows.Application;

namespace MI50FanControl
{
    public partial class App : WpfApplication
    {
        private static Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            const string mutexName = "Global\\MI50FanControl_SingleInstance_Mutex";
            bool smoke = e.Args.Contains("--ui-test");
            try
            {
                // The named handle's lifetime alone marks the running instance.
                _mutex = new Mutex(false, smoke ? mutexName + "_UiTest" : mutexName, out bool first);
                bool minimized = e.Args.Contains("--minimized", StringComparer.OrdinalIgnoreCase);
                if (!first)
                {
                    if (!minimized && !smoke && EventWaitHandle.TryOpenExisting(ShowEvent, out var signal))
                    {
                        using (signal) signal.Set();
                    }
                    Shutdown(smoke ? 2 : 0);
                    return;
                }

                base.OnStartup(e);
                if (!smoke)
                    _show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEvent);
                var window = new MainWindow(smoke);
                if (_show != null)
                    _listener = ThreadPool.RegisterWaitForSingleObject(_show, (_, _) =>
                        Dispatcher.InvokeAsync(window.RestoreWindow), null, Timeout.Infinite, false);
                if (smoke)
                {
                    window.ContentRendered += (_, _) =>
                    {
                        foreach (var language in new[] { "vi", "en" })
                        {
                            Services.LocalizationService.Instance.SetLanguage(language);
                            for (int variant = 0; variant < 3; variant++)
                            {
                                var prompt = new Views.SupportWindow(variant) { Owner = window };
                                if (prompt.Qr.Source is not System.Windows.Media.Imaging.BitmapSource image || image.PixelWidth < 1 ||
                                    (prompt.BankPanel.Visibility == Visibility.Visible) != (language == "vi") ||
                                    (prompt.CoffeePanel.Visibility == Visibility.Visible) != (language == "en") ||
                                    prompt.Invitation.Text.Length < 60 || prompt.Address.Text != Services.SupportPrompt.CoffeeUrl)
                                {
                                    Shutdown(4);
                                    return;
                                }
                                prompt.ToggleGuide.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                                if (prompt.Guide.Visibility != Visibility.Visible || prompt.StarredImage.Source == null ||
                                    !prompt.StepThree.Text.Contains("Starred") || prompt.RepoAddress.Text != Services.UpdateService.GitHubRepoUrl)
                                { Shutdown(6); return; }
                                prompt.ToggleGuide.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                                if (prompt.Donation.Visibility != Visibility.Visible) { Shutdown(7); return; }
                                prompt.Close();
                            }
                        }
                        var update = new Views.UpdateDialogView(new Services.UpdateInfo(), new Services.SettingsService(), new Services.UpdateService());
                        if (update.CleanInstall.IsChecked != false) { Shutdown(5); return; }
                        update.Close();
                        Shutdown(window.Icon == null ? 3 : 0);
                    };
                }
                if (minimized && !smoke) window.Hide();
                else window.Show();
            }
            catch (Exception ex)
            {
                if (!smoke) System.Windows.MessageBox.Show(ex.GetBaseException().Message, "MI50 Fan Control — " + Services.LocalizationService.Instance.Get("StartupError", "Startup error"));
                Shutdown(1);
            }
        }

        private const string ShowEvent = @"Local\MI50FanControl_Show";
        private EventWaitHandle? _show;
        private RegisteredWaitHandle? _listener;

        protected override void OnExit(ExitEventArgs e)
        {
            _listener?.Unregister(null);
            _show?.Dispose();
            _mutex?.Dispose();
            base.OnExit(e);
        }
    }
}
