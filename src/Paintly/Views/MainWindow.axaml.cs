using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Paintly.ViewModels;
namespace Paintly.Views;
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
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

    }
    private void MinimizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow(object? sender, RoutedEventArgs e) => Close();
    private void FitCanvas(object? sender,RoutedEventArgs e) => Viewport.FitToView();
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(e.Key==Key.D0 && e.KeyModifiers==KeyModifiers.Control) { Viewport.FitToView(); e.Handled=true; }
        base.OnKeyDown(e);
    }
    private void SelectColor(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string hex } && DataContext is MainViewModel vm) vm.SelectedColor = Brush.Parse(hex);
    }
    private async void OpenColorPicker(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        var current = vm.SelectedColor is ISolidColorBrush brush ? brush.Color : Colors.Black;
        var chosen = await ColorPickerDialog.ShowAsync(this, current, vm.Palette);
        if (chosen is { } color) vm.SelectedColor = new SolidColorBrush(color);
    }
    private void ToggleTheme(object? sender, RoutedEventArgs e)
    {
        if (Application.Current is { } app) app.RequestedThemeVariant = app.ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
    }
    private void ToggleFullscreen(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
    private async void ShowSettings(object? sender, RoutedEventArgs e)
    {
        if (Bounds.Width >= 1050) { SettingsPanel.IsVisible = !SettingsPanel.IsVisible; return; }
        var vm = (MainViewModel)DataContext!;
        ChromeDialog? dialog = null;
        var close = new IconButton { Label="Gotowe", Glyph="M4,12 L9,17 21,5", HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Right, Margin=new Thickness(12) };
        close.Click+=(_,_)=>dialog?.Close();
        var panel=new DockPanel(); DockPanel.SetDock(close,Dock.Bottom); panel.Children.Add(close);
        panel.Children.Add(new ToolSettingsView { DataContext=vm, Margin=new Thickness(12) }); dialog=new ChromeDialog(this,"Ustawienia",panel,340,Math.Min(650,Height*.9));
        await dialog.ShowDialog(this);
    }
}



