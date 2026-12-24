using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Paintly.ViewModels;

namespace Paintly.Views;

public partial class ToolSettingsSlimView : UserControl
{
    public ToolSettingsSlimView()
    {
        InitializeComponent();
        AddHandler(PointerWheelChangedEvent, OnSlimWheel, RoutingStrategies.Tunnel);
    }

    private void ShowShapes(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Control control)
            ToolPickers.Show(control, vm, true, PlacementMode.LeftEdgeAlignedTop);
    }

    private static void OnSlimWheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.Delta.Y == 0 || e.Source is not Visual source) return;
        var slider = source as Slider ?? source.FindAncestorOfType<Slider>();
        if (slider is null || !slider.Classes.Contains("slim")) return;
        double step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1;
        slider.Value = Math.Clamp(slider.Value + Math.Sign(e.Delta.Y) * step, slider.Minimum, slider.Maximum);
        e.Handled = true;
    }
}
