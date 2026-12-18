using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using MI50FanControl.Services;

namespace MI50FanControl.Views;

internal partial class SupportWindow : Window
{
    private readonly int _variant;
    private readonly LocalizationService _loc = LocalizationService.Instance;

    internal SupportWindow(int variant)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height - 32;
        _variant = variant;
        Address.Text = SupportPrompt.CoffeeUrl;
        RepoAddress.Text = UpdateService.GitHubRepoUrl;
        ApplyLanguage(this, EventArgs.Empty);
        _loc.LanguageChanged += ApplyLanguage;
        Closed += (_, _) => _loc.LanguageChanged -= ApplyLanguage;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private void ApplyLanguage(object? sender, EventArgs e)
    {
        bool vi = _loc.CurrentLanguage == "vi";
        Title = _loc["SupportTitle"];
        Heading.Text = _loc["SupportHeading"];
        Invitation.Text = _loc[$"SupportInvite{_variant}"];
        Thanks.Text = _loc["SupportThanks"];
        Dismiss.Content = _loc["SupportContinue"];
        BankPanel.Visibility = vi ? Visibility.Visible : Visibility.Collapsed;
        CoffeePanel.Visibility = vi ? Visibility.Collapsed : Visibility.Visible;
        ToggleGuide.Content = _loc[Guide.Visibility == Visibility.Visible ? "StarBack" : "StarOption"];
        GuideIntro.Text = _loc["StarIntro"];
        StepOne.Text = _loc["StarOne"];
        StepTwo.Text = _loc["StarTwo"];
        StepThree.Text = _loc["StarThree"];
        OpenRepo.Content = _loc["StarOpen"];
    }

    private void Guide_Click(object sender, RoutedEventArgs e)
    {
        bool open = Guide.Visibility != Visibility.Visible;
        Guide.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        Donation.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        ApplyLanguage(this, EventArgs.Empty);
    }

    private void Repo_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(UpdateService.GitHubRepoUrl) { UseShellExecute = true }); }
        catch (Exception)
        {
            Thanks.Text = _loc["BrowserFailed"];
            RepoAddress.Focus();
            RepoAddress.SelectAll();
        }
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e) => Close();

    private void Coffee_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(SupportPrompt.CoffeeUrl) { UseShellExecute = true }); }
        catch (Exception)
        {
            Thanks.Text = _loc["BrowserFailed"];
            Address.Focus();
            Address.SelectAll();
        }
    }
}
