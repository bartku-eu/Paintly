using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace Paintly.Views;

/// <summary>
/// Compact vertical slider used by the slim right rail. Track, fill and thumb are drawn on one exact
/// vertical axis through the control so they line up with the icon, value and caption above.
/// </summary>
public sealed class SlimSlider : Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<SlimSlider, double>(nameof(Value), 0, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<SlimSlider, double>(nameof(Minimum), 0);
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<SlimSlider, double>(nameof(Maximum), 100);

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    private const double ThumbRadius = 7, TrackWidth = 4, VerticalPadding = 8;

    public SlimSlider()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
        GotFocus += (_, _) => InvalidateVisual();
        LostFocus += (_, _) => InvalidateVisual();
    }

    static SlimSlider() => AffectsRender<SlimSlider>(ValueProperty, MinimumProperty, MaximumProperty);

    private (double Top, double Bottom, double CenterY) Geometry()
    {
        double top = VerticalPadding + ThumbRadius, bottom = Math.Max(top, Bounds.Height - VerticalPadding - ThumbRadius);
        double range = Maximum - Minimum;
        double fraction = range <= 0 ? 0 : Math.Clamp((Value - Minimum) / range, 0, 1);
        return (top, bottom, bottom - (bottom - top) * fraction);
    }

    public override void Render(DrawingContext context)
    {
        double width = Bounds.Width, height = Bounds.Height;
        if (width <= 0 || height <= 0) return;
        double centerX = width / 2;
        var (top, bottom, centerY) = Geometry();
        var accent = Resource("AccentBrush", "#399CFF");
        var track = Resource("EdgeBrush", "#D2DDE7");
        context.DrawLine(new Pen(track, TrackWidth, lineCap: PenLineCap.Round), new Point(centerX, top), new Point(centerX, bottom));
        context.DrawLine(new Pen(accent, TrackWidth, lineCap: PenLineCap.Round), new Point(centerX, centerY), new Point(centerX, bottom));
        if (IsFocused)
            context.DrawEllipse(null, new Pen(Resource("FocusBrush", "#1F7AE0"), 1.6), new Point(centerX, centerY), ThumbRadius + 3.5, ThumbRadius + 3.5);
        context.DrawEllipse(accent, null, new Point(centerX, centerY), ThumbRadius, ThumbRadius);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Pointer.Type != PointerType.Touch && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus();
        e.Pointer.Capture(this);
        SetFromPosition(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer.Captured != this) return;
        SetFromPosition(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer.Captured == this) e.Pointer.Capture(null);
        base.OnPointerReleased(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        double range = Maximum - Minimum;
        if (range <= 0) { base.OnKeyDown(e); return; }
        double baseStep = range >= 250 ? 5 : 1;
        double step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? baseStep * 5 : baseStep;
        switch (e.Key)
        {
            case Key.Up: case Key.Right: Value = Math.Min(Maximum, Value + step); break;
            case Key.Down: case Key.Left: Value = Math.Max(Minimum, Value - step); break;
            case Key.PageUp: Value = Math.Min(Maximum, Value + baseStep * 10); break;
            case Key.PageDown: Value = Math.Max(Minimum, Value - baseStep * 10); break;
            case Key.Home: Value = Minimum; break;
            case Key.End: Value = Maximum; break;
            default: base.OnKeyDown(e); return;
        }
        e.Handled = true;
    }

    private void SetFromPosition(Point point)
    {
        var (top, bottom, _) = Geometry();
        if (bottom <= top) return;
        double fraction = 1 - Math.Clamp((point.Y - top) / (bottom - top), 0, 1);
        Value = Minimum + (Maximum - Minimum) * fraction;
    }

    private static IBrush Resource(string key, string fallback)
        => Avalonia.Application.Current is { } app && app.TryGetResource(key, app.ActualThemeVariant, out var value) && value is IBrush brush
            ? brush : Brush.Parse(fallback);
}
