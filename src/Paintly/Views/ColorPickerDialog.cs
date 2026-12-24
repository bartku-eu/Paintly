using Avalonia.Controls;
using Avalonia.Media;

namespace Paintly.Views;

/// <summary>Visual HSV picker opened from the bottom palette; HEX stays available for precision.</summary>
public sealed record ColorPickerResult(Color? Color, string? Special);

public static class ColorPickerDialog
{
    public static async Task<ColorPickerResult?> ShowAsync(Window owner, Color initial, IReadOnlyList<string>? quickColors = null, IReadOnlyList<string>? customColors = null, IReadOnlyList<string>? recentColors = null)
    {
        var view = new ColorPickerView(initial, quickColors, customColors, recentColors);
        var actions = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Spacing = 8, Margin = new Avalonia.Thickness(18, 12, 18, 18) };
        var cancel = new Button { Content = "Anuluj" };
        var apply = new IconButton { Label = "Zastosuj", Glyph = "M4,12 L9,17 21,5", Classes = { "primary" } };
        actions.Children.Add(cancel); actions.Children.Add(apply);
        var body = new DockPanel();
        DockPanel.SetDock(actions, Dock.Bottom);
        body.Children.Add(actions);
        body.Children.Add(new ScrollViewer { Content = new StackPanel { Margin = new Avalonia.Thickness(18, 16, 18, 0), Children = { view } }, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        var ownerHeight = owner.Bounds.Height > 0 ? owner.Bounds.Height : 820;
        var dialog = new ChromeDialog(owner, "Kolor", body, 380, Math.Min(780, Math.Max(580, ownerHeight * .92)));
        cancel.Click += (_, _) => dialog.Close(null);
        apply.Click += (_, _) => dialog.Close(view.SelectedSpecial is { } special ? new ColorPickerResult(null, special) : new ColorPickerResult(view.Value, null));
        return await dialog.ShowDialog<ColorPickerResult?>(owner);
    }
}
