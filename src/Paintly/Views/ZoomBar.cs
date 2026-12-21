using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

using Paintly.Services;
namespace Paintly.Views;

/// <summary>
/// Compact zoom track with the thumb centred on the control, so it stays aligned with the
/// footer icons and cannot be clipped by the Fluent slider template.
/// </summary>
public sealed class ZoomBar : Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<ZoomBar, double>(nameof(Value), 100, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<ZoomBar, double>(nameof(Minimum), 10);
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<ZoomBar, double>(nameof(Maximum), 150);

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    private const double ThumbRadius = 8, TrackWidth = 4;

    public ZoomBar()
    {
        Focusable = true; Cursor = new Cursor(StandardCursorType.Hand);
        AutomationProperties.SetName(this, Localizer.T("Powiększenie"));
    }

    static ZoomBar() => AffectsRender<ZoomBar>(ValueProperty, MinimumProperty, MaximumProperty);

    public override void Render(DrawingContext context)
    {
        double width = Bounds.Width, center = Bounds.Height / 2;
        if (width <= ThumbRadius * 2) return;
        double range = Maximum - Minimum;
        double fraction = range <= 0 ? 0 : Math.Clamp((Value - Minimum) / range, 0, 1);
        double x = ThumbRadius + (width - ThumbRadius * 2) * fraction;
        var accent = Resource("AccentBrush", "#399CFF");
        var edge = Resource("EdgeBrush", "#324552");
        context.DrawLine(new Pen(edge, TrackWidth, lineCap: PenLineCap.Round), new Point(ThumbRadius, center), new Point(width - ThumbRadius, center));
        context.DrawLine(new Pen(accent, TrackWidth, lineCap: PenLineCap.Round), new Point(ThumbRadius, center), new Point(x, center));
        context.DrawEllipse(accent, null, new Point(x, center), ThumbRadius, ThumbRadius);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Pointer.Type != PointerType.Touch && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus();
        e.Pointer.Capture(this); SetFromPosition(e.GetPosition(this)); e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer.Captured != this) return;
        SetFromPosition(e.GetPosition(this)); e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer.Captured == this) e.Pointer.Capture(null);
        base.OnPointerReleased(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        double step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1;
        switch (e.Key)
        {
            case Key.Left: Value = Math.Max(Minimum, Value - step); break;
            case Key.Right: Value = Math.Min(Maximum, Value + step); break;
            case Key.Home: Value = Minimum; break;
            case Key.End: Value = Maximum; break;
            default: base.OnKeyDown(e); return;
        }
        e.Handled = true;
    }

    private void SetFromPosition(Point point)
    {
        double width = Bounds.Width;
        if (width <= ThumbRadius * 2) return;
        double fraction = Math.Clamp((point.X - ThumbRadius) / (width - ThumbRadius * 2), 0, 1);
        Value = Minimum + (Maximum - Minimum) * fraction;
    }

    private static IBrush Resource(string key, string fallback)
        => Avalonia.Application.Current is { } app && app.TryGetResource(key, app.ActualThemeVariant, out var value) && value is IBrush brush
            ? brush : Brush.Parse(fallback);
}
