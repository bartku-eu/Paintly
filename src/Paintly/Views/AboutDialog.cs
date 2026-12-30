using Avalonia.Controls;
using Avalonia.Layout;
using Paintly.Services;

namespace Paintly.Views;

public static class AboutDialog
{
    public static async Task ShowAsync(Window owner)
    {
        var body = new DockPanel();
        var close = new IconButton { Label = Localizer.T("Zamknij"), Glyph = "M5,5 L19,19 M19,5 L5,19", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(16, 0, 16, 16) };
        DockPanel.SetDock(close, Dock.Bottom);
        body.Children.Add(close);
        body.Children.Add(new AboutView());
        var dialog = new ChromeDialog(owner, Localizer.T("O programie"), body, 760, 520);
        close.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(owner);
    }
}
