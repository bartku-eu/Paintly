using Avalonia.Controls;
using Paintly.Services;

namespace Paintly.Views;

public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
        Logo.Source = RuntimeAssets.LoadLogo();
        VersionText.Text = AppInfo.Phase;
        BuildText.Text = Localizer.F("Build {0}", AppInfo.BuildId);
    }
}
