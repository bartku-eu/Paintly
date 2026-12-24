using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Paintly.ViewModels;

namespace Paintly.Views;

public partial class ToolSettingsView : UserControl
{
    public ToolSettingsView() => InitializeComponent();

    private async void PickColor(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || TopLevel.GetTopLevel(this) is not Window owner) return;
        var current = vm.SelectedColor is ISolidColorBrush brush ? brush.Color : Colors.Black;
        var chosen = await ColorPickerDialog.ShowAsync(owner, current, vm.Palette, vm.CustomColors, vm.RecentColors);
        if (chosen is null) return;
        if (chosen.Special is { } special) vm.SelectSpecial(special);
        else if (chosen.Color is { } color) vm.SelectedColor = new SolidColorBrush(color);
    }
}
