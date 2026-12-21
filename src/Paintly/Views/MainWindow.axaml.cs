using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Paintly.Services;
using Paintly.ViewModels;
namespace Paintly.Views;
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Icon = RuntimeAssets.LoadWindowIcon();
        BrandLogo.Source = RuntimeAssets.LoadLogo();
        Closing += OnClosing;
        Closed += (_, _) => { if (DataContext is MainViewModel vm) vm.Dispose(); };
        SizeChanged += (_, _) => UpdateLayoutMode();
        Deactivated += (_, _) => Viewport.CancelInput();
        PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty) MaximizeIcon.Data = Geometry.Parse(WindowState == WindowState.Maximized ? "M8,4 L20,4 20,16 M4,8 L16,8 16,20 4,20 Z" : "M4,4 L20,4 20,20 4,20 Z"); };
    }
    private bool closeApproved, closePending;
    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (closeApproved || DataContext is not MainViewModel vm) return;
        e.Cancel = true;
        if (closePending) return;
        closePending = true;
        try { if (await vm.RequestCloseAsync()) { closeApproved = true; Close(); } }
        finally { closePending = false; }
    }
    private bool? railCollapsed;
    private void ToggleToolRail(object? sender,RoutedEventArgs e) { railCollapsed=!(railCollapsed ?? (Bounds.Width<1050)); UpdateLayoutMode(); }
    private void UpdateLayoutMode()
    {
        var compact = Bounds.Width < 1050;
        Classes.Set("compact", compact);
        FileCommands.IsVisible = Bounds.Width >= 1120;
        ImageDimensions.IsVisible = Bounds.Width >= 760;
        ToolList.Width = (railCollapsed ?? compact) ? 44 : 190;
        SettingsPanel.IsVisible = !compact;
        ToolOptionsButton.IsVisible = compact;
        if (DataContext is MainViewModel viewModel) viewModel.CompactLayout = compact;
    }
    private void MinimizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow(object? sender, RoutedEventArgs e) => Close();
    private void FitCanvas(object? sender,RoutedEventArgs e) => Viewport.FitToView();
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(e.Key==Key.D0 && e.KeyModifiers==KeyModifiers.Control) { Viewport.FitToView(); e.Handled=true; }
        else if(DataContext is MainViewModel vm && !IsTextEntry(e.Source) && HandleShortcut(vm, e)) e.Handled=true;
        base.OnKeyDown(e);
    }

    private static bool IsTextEntry(object? source) => source is TextBox or NumericUpDown or ComboBox or AutoCompleteBox;

    private static readonly Dictionary<Key, string> ToolKeys = new()
    {
        [Key.B] = "Pędzel", [Key.P] = "Ołówek", [Key.E] = "Gumka", [Key.G] = "Wiadro", [Key.I] = "Pipeta",
        [Key.T] = "Tekst", [Key.R] = "Figury", [Key.M] = "Zaznaczanie", [Key.H] = "Przesuwanie",
    };

    public static bool HandleShortcut(MainViewModel vm, KeyEventArgs e)
    {
        var modifiers = e.KeyModifiers;
        if (modifiers == KeyModifiers.Control && e.Key is Key.OemPlus or Key.Add) { vm.Zoom = Math.Round(vm.Zoom * 1.25); return true; }
        if (modifiers == KeyModifiers.Control && e.Key is Key.OemMinus or Key.Subtract) { vm.Zoom = Math.Round(vm.Zoom / 1.25); return true; }
        if (modifiers == KeyModifiers.None && ToolKeys.TryGetValue(e.Key, out var toolName))
        {
            vm.SelectedTool = vm.Tools.First(t => t.Name == toolName);
            return true;
        }
        if (modifiers == KeyModifiers.None && e.Key == Key.X) { vm.SwapColors(); return true; }
        int step = modifiers == KeyModifiers.Shift ? 10 : 1;
        if (modifiers is KeyModifiers.None or KeyModifiers.Shift && e.Key == Key.OemOpenBrackets) { vm.BrushSize -= step; return true; }
        if (modifiers is KeyModifiers.None or KeyModifiers.Shift && e.Key == Key.OemCloseBrackets) { vm.BrushSize += step; return true; }
        return false;
    }

    private void SwatchReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton == MouseButton.Right && sender is Button { Tag: string hex } && DataContext is MainViewModel vm)
        {
            vm.SetSecondaryHex(hex);
            e.Handled = true;
        }
    }

    private void SwatchSetSecondary(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string hex } && DataContext is MainViewModel vm) vm.SetSecondaryHex(hex);
    }

    private void SwatchRemove(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string hex } && DataContext is MainViewModel vm) vm.RemoveCustomColor(hex);
    }

    private void AddCustomColor(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.AddCustomColor();
    }

    private void SwapColors(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.SwapColors();
    }
    private void SelectColor(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string hex } && DataContext is MainViewModel vm) vm.SelectedColor = Brush.Parse(hex);
    }
    private async void OpenColorPicker(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        var current = vm.SelectedColor is ISolidColorBrush brush ? brush.Color : Colors.Black;
        var chosen = await ColorPickerDialog.ShowAsync(this, current, vm.Palette, vm.CustomColors, vm.RecentColors);
        if (chosen is { } color) vm.SelectedColor = new SolidColorBrush(color);
    }
    private void SetTheme(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string theme } && DataContext is MainViewModel vm) vm.Theme = theme;
    }
    private void ToggleFullscreen(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
    private async void ShowSettings(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) await SettingsDialog.ShowAsync(this, vm);
    }

    private async void ShowAbout(object? sender, RoutedEventArgs e) => await AboutDialog.ShowAsync(this);

    private async void ShowToolOptions(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        ChromeDialog? dialog = null;
        var close = new IconButton { Label = Services.Localizer.T("Gotowe"), Glyph = "M4,12 L9,17 21,5", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Margin = new Thickness(12) };
        close.Click += (_, _) => dialog?.Close();
        var panel = new DockPanel(); DockPanel.SetDock(close, Dock.Bottom); panel.Children.Add(close);
        panel.Children.Add(new ToolSettingsView { DataContext = vm, Margin = new Thickness(12) });
        dialog = new ChromeDialog(this, Services.Localizer.T("Parametry narzędzia"), panel, 300, Math.Min(650, Height * .9));
        await dialog.ShowDialog(this);
    }
}
