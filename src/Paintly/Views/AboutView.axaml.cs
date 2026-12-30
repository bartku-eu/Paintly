using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Paintly.Services;

namespace Paintly.Views;

public partial class AboutView : UserControl
{
    private const string WebsiteAddress = "https://bartku.eu";
    private const string GitHubAddress = "https://github.bartku.eu";
    private const double NarrowThreshold = 560;
    private bool? narrow;

    public AboutView()
    {
        InitializeComponent();
        Logo.Source = RuntimeAssets.LoadLogo();
        VersionText.Text = AppInfo.Phase;
        BuildText.Text = AppInfo.BuildId;
        CopyrightText.Text = $"© {DateTime.Now.Year} BARTKU.EU";
        SizeChanged += (_, _) => ApplyLayout(Bounds.Width);
    }

    private void ApplyLayout(double width)
    {
        if (width <= 0) return;
        var compact = width < NarrowThreshold;
        if (narrow == compact) return;
        narrow = compact;

        PanesGrid.ColumnDefinitions.Clear();
        PanesGrid.RowDefinitions.Clear();
        if (compact)
        {
            PanesGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            PanesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            PanesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            PanesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(AppPane, 0); Grid.SetColumn(AppPane, 0);
            Grid.SetRow(PaneSeparator, 1); Grid.SetColumn(PaneSeparator, 0);
            Grid.SetRow(CreatorPane, 2); Grid.SetColumn(CreatorPane, 0);

            PaneSeparator.Width = double.NaN;
            PaneSeparator.Height = 1;
            PaneSeparator.HorizontalAlignment = HorizontalAlignment.Stretch;
            PaneSeparator.VerticalAlignment = VerticalAlignment.Stretch;

            AppPane.Margin = new Thickness(16);
            CreatorPane.Margin = new Thickness(16);
            Logo.Width = Logo.Height = 48;
        }
        else
        {
            PanesGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(3, GridUnitType.Star)));
            PanesGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Pixel)));
            PanesGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(2, GridUnitType.Star)));
            PanesGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(AppPane, 0); Grid.SetColumn(AppPane, 0);
            Grid.SetRow(PaneSeparator, 0); Grid.SetColumn(PaneSeparator, 1);
            Grid.SetRow(CreatorPane, 0); Grid.SetColumn(CreatorPane, 2);

            PaneSeparator.Width = 1;
            PaneSeparator.Height = double.NaN;
            PaneSeparator.HorizontalAlignment = HorizontalAlignment.Stretch;
            PaneSeparator.VerticalAlignment = VerticalAlignment.Stretch;

            AppPane.Margin = new Thickness(24, 20);
            CreatorPane.Margin = new Thickness(24, 20);
            Logo.Width = Logo.Height = 56;
        }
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
