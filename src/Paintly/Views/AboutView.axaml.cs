using Avalonia.Controls;
using Avalonia.Interactivity;
using Paintly.Services;

namespace Paintly.Views;

public partial class AboutView : UserControl
{
    private const string WebsiteAddress = "https://bartku.eu";
    private const string GitHubAddress = "https://github.bartku.eu";

    public AboutView()
    {
        InitializeComponent();
        Logo.Source = RuntimeAssets.LoadLogo();
        VersionText.Text = AppInfo.Phase;
        BuildText.Text = Localizer.F("Build {0}", AppInfo.BuildId);
    }

    private async void OpenWebsite(object? sender, RoutedEventArgs e) => await OpenAsync(WebsiteAddress);
    private async void OpenGitHub(object? sender, RoutedEventArgs e) => await OpenAsync(GitHubAddress);

    private async Task OpenAsync(string address)
    {
        var launcher = TopLevel.GetTopLevel(this)?.Launcher;
        if (launcher is null) return;
        try { await launcher.LaunchUriAsync(new Uri(address)); }
        catch (Exception) { /* Opening the system browser is best-effort and must not close or break About. */ }
    }
}
