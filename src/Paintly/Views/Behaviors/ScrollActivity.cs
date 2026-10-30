using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
namespace Paintly.Views.Behaviors;

/// <summary>Shows each viewer's scrollbars only during scrolling, without changing layout.</summary>
public sealed class ScrollActivity : AvaloniaObject
{
    public static readonly AttachedProperty<bool> EnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollActivity, ScrollViewer, bool>("Enabled");
    public static bool GetEnabled(ScrollViewer viewer) => viewer.GetValue(EnabledProperty);
    public static void SetEnabled(ScrollViewer viewer, bool value) => viewer.SetValue(EnabledProperty, value);
    static ScrollActivity()
    {
        EnabledProperty.Changed.AddClassHandler<ScrollViewer>((viewer, e) =>
        {
            if (e.NewValue is true) _ = new Activity(viewer);
        });
    }
    private sealed class Activity
    {
        private readonly ScrollViewer viewer;
        private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(850) };
        public Activity(ScrollViewer viewer)
        {
            this.viewer = viewer;
            viewer.ScrollChanged += OnScroll;
            viewer.AddHandler(InputElement.PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel, true);
            viewer.DetachedFromVisualTree += (_, _) => Hide();
            timer.Tick += (_, _) => Hide();
        }
        private void OnScroll(object? sender, ScrollChangedEventArgs e)
        {
            if (e.OffsetDelta != default) Show();
        }
        private void OnWheel(object? sender, PointerWheelEventArgs e) => Show();
        private void Show()
        {
            viewer.Classes.Add("scrolling");
            timer.Stop();
            timer.Start();
        }
        private void Hide()
        {
            timer.Stop();
            viewer.Classes.Remove("scrolling");
        }
    }
}
