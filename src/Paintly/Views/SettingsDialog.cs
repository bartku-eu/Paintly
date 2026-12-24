using Avalonia.Controls;
using Avalonia.Layout;
using Paintly.ViewModels;
using Paintly.Services;

namespace Paintly.Views;

/// <summary>Application settings: language, theme, interface mode, touch and pen behaviour. Changes apply and save immediately.</summary>
public static class SettingsDialog
{
    public static async Task ShowAsync(Window owner, MainViewModel viewModel)
    {
        var view = new SettingsView { DataContext = viewModel };
        var actions = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Avalonia.Thickness(16, 0, 16, 16) };
        var about = new Button { Content = Localizer.T("O programie"), VerticalAlignment = VerticalAlignment.Center };
        var done = new IconButton { Label = Localizer.T("Gotowe"), Glyph = "M4,12 L9,17 21,5", Classes = { "primary" }, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(about, 0); Grid.SetColumn(done, 2); actions.Children.Add(about); actions.Children.Add(done);
        var body = new DockPanel();
        DockPanel.SetDock(actions, Dock.Bottom);
        body.Children.Add(actions);
        body.Children.Add(view);
        var ownerHeight = owner.Bounds.Height > 0 ? owner.Bounds.Height : 820;
        var dialog = new ChromeDialog(owner, Localizer.T("Ustawienia"), body, 420, Math.Min(660, Math.Max(540, ownerHeight * .9)));
        about.Click += async (_, _) => await AboutDialog.ShowAsync(dialog);
        done.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(owner);
    }
}
