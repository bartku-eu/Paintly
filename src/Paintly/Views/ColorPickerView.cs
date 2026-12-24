using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Paintly.Models;

using Paintly.Services;
namespace Paintly.Views;

/// <summary>Visual HSV picker; HEX remains available for precise entry.</summary>
public sealed class ColorPickerView : UserControl
{
    private bool syncing;
    public ColorField Field { get; } = new() { Height = 170 };
    public HueBar Bar { get; } = new() { Height = 28, Margin = new Thickness(0, 12, 0, 0) };
    public TextBox HexBox { get; } = new() { Text = "#000000", MaxLength = 7, Width = 120, VerticalAlignment = VerticalAlignment.Center };
    public Border Preview { get; } = new() { Height = 42, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), BorderBrush = Brush.Parse("#556A7B") };
    public TextBlock Error { get; } = new() { Foreground = Brush.Parse("#E87979"), FontSize = 11, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    public Color Value => ColorMath.FromHsv(Field.Hue, Field.Saturation, Field.Value);
    public string? SelectedSpecial { get; private set; }
    public Action<string>? SpecialPicked;

    public ColorPickerView(Color initial, IReadOnlyList<string>? quickColors = null, IReadOnlyList<string>? customColors = null, IReadOnlyList<string>? recentColors = null)
    {
        AutomationProperties.SetName(HexBox, "Kolor HEX");
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(new TextBlock { Text = Localizer.T("Przeciągnij po polu, aby ustawić nasycenie i jasność. Pasek ustawia odcień."), FontSize = 11, Opacity = .65, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(Field); panel.Children.Add(Bar);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(Preview);
        var hexPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        hexPanel.Children.Add(new TextBlock { Text = "HEX", VerticalAlignment = VerticalAlignment.Center, FontSize = 12 }); hexPanel.Children.Add(HexBox);
        Grid.SetColumn(hexPanel, 1); row.Children.Add(hexPanel);
        panel.Children.Add(row); panel.Children.Add(Error);
        panel.Children.Add(SpecialPalette());
        if (quickColors is { Count: > 0 }) panel.Children.Add(QuickPalette("Szybka paleta", quickColors));
        if (customColors is { Count: > 0 }) panel.Children.Add(QuickPalette("Paleta własna", customColors));
        if (recentColors is { Count: > 0 }) panel.Children.Add(QuickPalette("Ostatnio używane", recentColors));
        Content = panel;

        Field.Picked += () => { SelectedSpecial = null; Bar.Hue = Field.Hue; Refresh(); };
        Bar.Picked += () => { SelectedSpecial = null; Field.Hue = Bar.Hue; Refresh(); };
        HexBox.TextChanged += (_, _) =>
        {
            if (syncing) return;
            if (!ColorMath.TryParseHex(HexBox.Text, out var parsed))
            {
                Error.IsVisible = true; Error.Text = Localizer.T("Wpisz # i sześć cyfr, np. #399CFF."); return;
            }
            Error.IsVisible = false;
            Set(parsed, updateHex: false);
        };
        Set(initial);
    }

    private Control QuickPalette(string title, IReadOnlyList<string> quickColors)
    {
        var section = new StackPanel { Spacing = 4 };
        section.Children.Add(new TextBlock { Text = Localizer.T(title), FontSize = 12, Opacity = .7, Margin = new Thickness(0, 4, 0, 0) });
        var wrap = new WrapPanel { ItemWidth = 34, ItemHeight = 34 };
        foreach (var quick in quickColors)
        {
            if (!ColorMath.TryParseHex(quick, out var quickColor)) continue;
            var swatch = new Button
            {
                Width = 30, Height = 30, MinHeight = 30, Padding = new Thickness(0), Classes = { "flat" },
                CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(quickColor), Margin = new Thickness(2), Tag = quick
            };
            AutomationProperties.SetName(swatch, quick);
            ToolTip.SetTip(swatch, quick);
            swatch.Click += (_, _) => SelectQuick(quick);
            wrap.Children.Add(swatch);
        }
        section.Children.Add(wrap);
        return section;
    }

    private Control SpecialPalette()
    {
        var section = new StackPanel { Spacing = 4 };
        section.Children.Add(new TextBlock { Text = Localizer.T("Kolory specjalne"), FontSize = 12, Opacity = .7, Margin = new Thickness(0, 4, 0, 0) });
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        Button Make(string id, string label, IBrush background)
        {
            var button = new Button { Width = 36, Height = 36, MinHeight = 36, Padding = new Thickness(0), Classes = { "flat" }, CornerRadius = new CornerRadius(18), Background = background };
            AutomationProperties.SetName(button, Localizer.T(label));
            ToolTip.SetTip(button, Localizer.T(label));
            button.Click += (_, _) => SelectSpecial(id);
            return button;
        }
        var gold = new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight, GradientStops = { new GradientStop(Color.Parse("#FFF3B0"), 0), new GradientStop(Color.Parse("#D9A62E"), .55), new GradientStop(Color.Parse("#9C6B12"), 1) } };
        var rainbow = new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight, GradientStops = { new GradientStop(Color.Parse("#FF4D4D"), 0), new GradientStop(Color.Parse("#FFD24D"), .22), new GradientStop(Color.Parse("#5DD177"), .45), new GradientStop(Color.Parse("#22D3EE"), .65), new GradientStop(Color.Parse("#399CFF"), .82), new GradientStop(Color.Parse("#8A55E8"), 1) } };
        row.Children.Add(Make("gold", "Złoty z brokatem", gold));
        row.Children.Add(Make("rainbow", "Tęcza (gradient)", rainbow));
        section.Children.Add(row);
        return section;
    }

    public void SelectSpecial(string id)
    {
        if (id is not ("gold" or "rainbow")) return;
        SelectedSpecial = id;
        var gradient = id == "gold"
            ? new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight, GradientStops = { new GradientStop(Color.Parse("#FFF3B0"), 0), new GradientStop(Color.Parse("#D9A62E"), .55), new GradientStop(Color.Parse("#9C6B12"), 1) } }
            : new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight, GradientStops = { new GradientStop(Color.Parse("#FF4D4D"), 0), new GradientStop(Color.Parse("#FFD24D"), .22), new GradientStop(Color.Parse("#5DD177"), .45), new GradientStop(Color.Parse("#22D3EE"), .65), new GradientStop(Color.Parse("#399CFF"), .82), new GradientStop(Color.Parse("#8A55E8"), 1) } };
        Preview.Background = gradient;
        SpecialPicked?.Invoke(id);
    }

    /// <summary>Selects a palette entry exactly as its swatch does.</summary>
    public void SelectQuick(string hex)
    {
        if (!ColorMath.TryParseHex(hex, out var color)) return;
        SelectedSpecial = null;
        Set(color);
    }

    public void EnterHex(string text)
    {
        SelectedSpecial = null;
        HexBox.Text = text;
        if (!ColorMath.TryParseHex(text, out var color))
        {
            Error.IsVisible = true;
            Error.Text = Localizer.T("Wpisz # i sześć cyfr, np. #399CFF.");
            return;
        }
        Set(color);
    }

    private void Set(Color color, bool updateHex = true)
    {
        if (updateHex) SelectedSpecial = null;
        var (hue, saturation, value) = ColorMath.ToHsv(color);
        Field.Hue = hue; Field.Saturation = saturation; Field.Value = value; Bar.Hue = hue;
        if (updateHex && !HexBox.IsFocused)
        {
            syncing = true; HexBox.Text = ColorMath.ToHex(color); syncing = false;
        }
        Error.IsVisible = false;
        Preview.Background = new SolidColorBrush(color);
    }

    private void Refresh()
    {
        Preview.Background = new SolidColorBrush(Value);
        if (!HexBox.IsFocused)
        {
            syncing = true; HexBox.Text = ColorMath.ToHex(Value); syncing = false;
            Error.IsVisible = false;
        }
    }
}
