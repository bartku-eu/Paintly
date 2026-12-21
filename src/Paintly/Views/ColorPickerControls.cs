using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Paintly.Models;

using Paintly.Services;
namespace Paintly.Views;

/// <summary>HSV square: hue from the parent, horizontal saturation, vertical brightness.</summary>
public sealed class ColorField : Control
{
    public static readonly StyledProperty<double> HueProperty = AvaloniaProperty.Register<ColorField, double>(nameof(Hue));
    public static readonly StyledProperty<double> SaturationProperty = AvaloniaProperty.Register<ColorField, double>(nameof(Saturation), 1);
    public static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<ColorField, double>(nameof(Value), 1);
    public double Hue { get => GetValue(HueProperty); set => SetValue(HueProperty, value); }
    public double Saturation { get => GetValue(SaturationProperty); set => SetValue(SaturationProperty, Math.Clamp(value, 0, 1)); }
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, Math.Clamp(value, 0, 1)); }
    public event Action? Picked;
    public ColorField()
    {
        ClipToBounds = true; Focusable = true;
        AutomationProperties.SetName(this, Localizer.T("Nasycenie i jasność koloru"));
    }
    static ColorField()
    {
        AffectsRender<ColorField>(HueProperty, SaturationProperty, ValueProperty);
        HueProperty.Changed.AddClassHandler<ColorField>((field, _) => field.InvalidateVisual());
    }
    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        using (context.PushClip(new RoundedRect(bounds, 8)))
        {
            var hue = ColorMath.FromHsv(Hue, 1, 1);
            context.DrawRectangle(new SolidColorBrush(hue), null, bounds);
            context.DrawRectangle(new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Colors.White, 0), new GradientStop(Color.FromArgb(0, 255, 255, 255), 1) }
            }, null, bounds);
            context.DrawRectangle(new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.FromArgb(0, 0, 0, 0), 0), new GradientStop(Colors.Black, 1) }
            }, null, bounds);
        }
        var point = new Point(Math.Clamp(Saturation * Bounds.Width, 7, Math.Max(7, Bounds.Width - 7)),
            Math.Clamp((1 - Value) * Bounds.Height, 7, Math.Max(7, Bounds.Height - 7)));
        context.DrawEllipse(null, new Pen(Avalonia.Media.Brushes.Black, 3), point, 7, 7);
        context.DrawEllipse(null, new Pen(Avalonia.Media.Brushes.White, 1.6), point, 7, 7);
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Pointer.Capture(this);
        SetFromPosition(e.GetPosition(this)); e.Handled = true;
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
        double step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? .1 : .01;
        switch (e.Key)
        {
            case Key.Left: Saturation -= step; break;
            case Key.Right: Saturation += step; break;
            case Key.Up: Value += step; break;
            case Key.Down: Value -= step; break;
            default: base.OnKeyDown(e); return;
        }
        Picked?.Invoke(); e.Handled = true;
    }
    private void SetFromPosition(Point point)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
        Saturation = point.X / Bounds.Width;
        Value = 1 - point.Y / Bounds.Height;
        Picked?.Invoke();
    }
}

/// <summary>Hue strip with a draggable marker.</summary>
public sealed class HueBar : Control
{
    public static readonly StyledProperty<double> HueProperty = AvaloniaProperty.Register<HueBar, double>(nameof(Hue));
    public double Hue { get => GetValue(HueProperty); set => SetValue(HueProperty, ((value % 360) + 360) % 360); }
    public event Action? Picked;
    public HueBar()
    {
        ClipToBounds = true; Focusable = true;
        AutomationProperties.SetName(this, Localizer.T("Odcień koloru"));
    }
    static HueBar() => AffectsRender<HueBar>(HueProperty);
    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
        };
        for (int i = 0; i <= 6; i++) brush.GradientStops.Add(new GradientStop(ColorMath.FromHsv(i * 60, 1, 1), i / 6.0));
        using (context.PushClip(new RoundedRect(bounds, bounds.Height / 2)))
            context.DrawRectangle(brush, null, bounds);
        double x = Math.Clamp(Math.Clamp(Hue / 360, 0, 1) * Bounds.Width, 8, Math.Max(8, Bounds.Width - 8));
        context.DrawEllipse(null, new Pen(Avalonia.Media.Brushes.Black, 3), new Point(x, Bounds.Height / 2), 8, 8);
        context.DrawEllipse(null, new Pen(Avalonia.Media.Brushes.White, 1.6), new Point(x, Bounds.Height / 2), 8, 8);
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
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
        int step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1;
        switch (e.Key)
        {
            case Key.Left: Hue -= step; break;
            case Key.Right: Hue += step; break;
            default: base.OnKeyDown(e); return;
        }
        Picked?.Invoke(); e.Handled = true;
    }
    private void SetFromPosition(Point point)
    {
        if (Bounds.Width <= 0) return;
        Hue = Math.Clamp(point.X / Bounds.Width, 0, .9999) * 360;
        Picked?.Invoke();
    }
}
