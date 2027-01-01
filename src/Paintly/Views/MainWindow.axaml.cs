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
        Opened += (_, _) => { if (InputDiagnostics.Enabled) InputDiagnostics.Write($"WINDOW opened renderScaling={InputDiagnostics.F(RenderScaling)} bounds={InputDiagnostics.F(Bounds.Width)}x{InputDiagnostics.F(Bounds.Height)}"); };
        Closed += (_, _) => { InputDiagnostics.Write("WINDOW closed"); if (DataContext is MainViewModel vm) vm.Dispose(); InputDiagnostics.Shutdown(); };
        SizeChanged += (_, _) => UpdateLayoutMode();
        DataContextChanged += (_, _) => { UpdateLayoutMode(); };
        Deactivated += (_, _) => Viewport.CancelInput();
        PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty) MaximizeIcon.Data = Geometry.Parse(WindowState == WindowState.Maximized ? "M8,8 L18,8 C18.6,8 19,8.4 19,9 L19,17 C19,17.6 18.6,18 18,18 L9,18 C8.4,18 8,17.6 8,17 Z M5,15 L5,6 C5,5.4 5.4,5 6,5 L15,5" : "M6,6 L18,6 C18.6,6 19,6.4 19,7 L19,17 C19,17.6 18.6,18 18,18 L6,18 C5.4,18 5,17.6 5,17 L5,7 C5,6.4 5.4,6 6,6 Z"); };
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
    private MainViewModel? boundModel;
    private void UpdateLayoutMode()
    {
        if (DataContext is MainViewModel model && !ReferenceEquals(model, boundModel))
        {
            if (boundModel is not null) boundModel.PropertyChanged -= SettingsChanged;
            boundModel = model; boundModel.PropertyChanged += SettingsChanged;
        }
        var compact = (DataContext as MainViewModel)?.LayoutMode == "Compact";
        Classes.Set("compact", compact);
        FileCommands.IsVisible = Bounds.Width >= 720;
        ImageDimensions.IsVisible = Bounds.Width >= 700;
        ToolList.Width = compact ? 36 : 156;
        ToolPanelCard.Width = compact ? 48 : 184;
        ToolPanelCard.Padding = new Thickness(compact ? 5 : 6);
        RailTitle.IsVisible = !compact;
        // The right card mirrors the left card: same total width, padding and outer gap.
        // Compact cards are 48 DIP wide (1 DIP border + 5 DIP padding + 36 DIP content).
        SettingsPanel.Width = compact ? 48 : 184;
        SettingsPanel.Padding = new Thickness(compact ? 5 : 6);
        var showSidebar = (DataContext as MainViewModel)?.ShowRightSidebar != false;
        SettingsHost.IsVisible = showSidebar;
        SettingsPanel.IsVisible = showSidebar;
        SettingsPanel.MaxHeight = Math.Max(120, Bounds.Height - 88);
        FullToolSettings.IsVisible = !compact;
        SlimPanelCard.IsVisible = compact;
        SlimPanelCard.MaxHeight = Math.Max(120, Bounds.Height - 88);
        ToolOptionsButton.IsVisible = compact && !SettingsPanel.IsVisible;
        if (DataContext is MainViewModel viewModel) viewModel.CompactLayout = compact;
    }
    private void SettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.LayoutMode) or nameof(MainViewModel.ShowRightSidebar)) UpdateLayoutMode();
    }
    private void ToggleRightSidebar(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowRightSidebar = !vm.ShowRightSidebar;
    }
    private async void ShowSettings(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) await SettingsDialog.ShowAsync(this, vm);
    }
    private void MinimizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow(object? sender, RoutedEventArgs e) => Close();
    private void FitCanvas(object? sender,RoutedEventArgs e) => Viewport.FitToView();
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if(e.Handled) { base.OnKeyDown(e); return; }
        if(e.Key==Key.D0 && e.KeyModifiers==KeyModifiers.Control) { Viewport.FitToView(); e.Handled=true; }
        else if(DataContext is MainViewModel vm && !IsTextEntry(e.Source))
        {
            if(HandleCommandShortcut(vm, e) || HandleShortcut(vm, e)) e.Handled=true;
        }
        base.OnKeyDown(e);
    }

    private static bool IsTextEntry(object? source) => source is TextBox or NumericUpDown or ComboBox or AutoCompleteBox;

    /// <summary>Document and clipboard shortcuts. Handled after text editors had their chance, so typing keeps native undo/copy/paste.</summary>
    private static bool HandleCommandShortcut(MainViewModel vm, KeyEventArgs e)
    {
        var m = e.KeyModifiers;
        if(m == KeyModifiers.None && e.Key == Key.Delete) { if(vm.DeleteCommand.CanExecute(null)) vm.DeleteCommand.Execute(null); return true; }
        if(m == KeyModifiers.Control)
        {
            switch(e.Key)
            {
                case Key.N: if(vm.NewCommand.CanExecute(null)) vm.NewCommand.Execute(null); return true;
                case Key.O: if(vm.OpenCommand.CanExecute(null)) vm.OpenCommand.Execute(null); return true;
                case Key.S: if(vm.SaveCommand.CanExecute(null)) vm.SaveCommand.Execute(null); return true;
                case Key.Z: if(vm.UndoCommand.CanExecute(null)) vm.UndoCommand.Execute(null); return true;
                case Key.Y: if(vm.RedoCommand.CanExecute(null)) vm.RedoCommand.Execute(null); return true;
                case Key.C: if(vm.CopyCommand.CanExecute(null)) vm.CopyCommand.Execute(null); return true;
                case Key.X: if(vm.CutCommand.CanExecute(null)) vm.CutCommand.Execute(null); return true;
                case Key.V: if(vm.PasteCommand.CanExecute(null)) vm.PasteCommand.Execute(null); return true;
                case Key.A: if(vm.SelectAllCommand.CanExecute(null)) vm.SelectAllCommand.Execute(null); return true;
                case Key.D: if(vm.DeselectCommand.CanExecute(null)) vm.DeselectCommand.Execute(null); return true;
            }
        }
        if(m == (KeyModifiers.Control | KeyModifiers.Shift) && e.Key == Key.S) { if(vm.SaveAsCommand.CanExecute(null)) vm.SaveAsCommand.Execute(null); return true; }
        if(m == (KeyModifiers.Control | KeyModifiers.Shift) && e.Key == Key.Z) { if(vm.RedoCommand.CanExecute(null)) vm.RedoCommand.Execute(null); return true; }
        return false;
    }

    private static readonly Dictionary<Key, string> ToolKeys = new()
    {
        [Key.B] = "Pisak", [Key.P] = "Ołówek", [Key.E] = "Gumka", [Key.G] = "Wiadro", [Key.I] = "Pipeta",
        [Key.T] = "Tekst", [Key.V] = "Kursor", [Key.R] = "Figury", [Key.M] = "Zaznaczanie", [Key.H] = "Przesuwanie", [Key.W] = "Różdżka",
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
        if (chosen is null) return;
        if (chosen.Special is { } special) vm.SelectSpecial(special);
        else if (chosen.Color is { } color) vm.SelectedColor = new SolidColorBrush(color);
    }
    private void SetTheme(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string theme } && DataContext is MainViewModel vm) vm.Theme = theme;
    }
    private void ToggleFullscreen(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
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
