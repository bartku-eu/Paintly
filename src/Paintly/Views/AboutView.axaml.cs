using Avalonia.Controls;
using Paintly.Services;

namespace Paintly.Views;

public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
        Logo.Source = RuntimeAssets.LoadLogo();
        VersionText.Text = Localizer.F("Wersja {0}", AppInfo.Version);
        BuildText.Text = Localizer.F("Build {0}", AppInfo.Build);
    }
}
