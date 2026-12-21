using Avalonia.Controls;
using Avalonia.Layout;
using Paintly.ViewModels;
using Paintly.Services;

namespace Paintly.Views;

/// <summary>Application settings: language, theme and touch/pen behaviour. Changes apply and save immediately.</summary>
public static class SettingsDialog
{
    public static async Task ShowAsync(Window owner, MainViewModel viewModel)
    {
        var view = new SettingsView { DataContext = viewModel };
        var done = new IconButton { Label = Localizer.T("Gotowe"), Glyph = "M4,12 L9,17 21,5", Classes = { "primary" }, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(16, 0, 16, 16) };
        var body = new DockPanel();
        DockPanel.SetDock(done, Dock.Bottom);
        body.Children.Add(done);
        body.Children.Add(view);
        var dialog = new ChromeDialog(owner, Localizer.T("Ustawienia"), body, 420, 600);
        done.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(owner);
    }
}
