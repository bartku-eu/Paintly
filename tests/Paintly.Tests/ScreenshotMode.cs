using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Paintly.Services;
using Paintly.ViewModels;
using Paintly.Views;

static class ScreenshotMode
{
    public static void Run(string directory)
    {
        AppBuilder.Configure<Paintly.App>().UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();
        Directory.CreateDirectory(directory);
        using var vm = new MainViewModel(new Dialogs());
        var window = new MainWindow { DataContext = vm, Width = 1240, Height = 820 };
        window.Show(); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-dark.png"));
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-light.png"));
        vm.Language = "en";
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-en.png"));
        vm.Language = "pl";
        foreach (var (tool, file) in new[] { ("Tekst", "tool-text.png"), ("Figury", "tool-shapes.png"), ("Zaznaczanie", "tool-selection.png"), ("Wiadro", "tool-bucket.png") })
        {
            vm.SelectedTool = vm.Tools.First(t => t.Name == tool);
            window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Capture(window, Path.Combine(directory, file));
        }
        var shapesButton = window.GetVisualDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Prostokąt");
        var shapesFlyout = ToolPickers.Show(shapesButton, vm, true);
        Dispatcher.UIThread.RunJobs(); Thread.Sleep(300); Dispatcher.UIThread.RunJobs();
        if (shapesFlyout.Content is Control flyoutContent && TopLevel.GetTopLevel(flyoutContent) is { } flyoutRoot)
        { flyoutRoot.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Capture(flyoutRoot, Path.Combine(directory, "shapes-flyout.png")); }
        shapesFlyout.Hide(); Dispatcher.UIThread.RunJobs();
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Pędzel");
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        window.FindControl<Button>("RailToggle")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-slim.png"));
        window.Width = 800; window.Height = 1050; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-compact.png"));
        var appSettings = new ChromeDialog(window, "Ustawienia", WithDialogFooter(new SettingsView { DataContext = vm }, "Gotowe", "M4,12 L9,17 21,5", true), 420, 600);
        appSettings.Show(); appSettings.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(appSettings, Path.Combine(directory, "settings-app.png"));
        appSettings.Close();
        var about = new ChromeDialog(window, "O programie", WithDialogFooter(new AboutView(), "Zamknij", "M5,5 L19,19 M19,5 L5,19", false), 420, 620);
        about.Show(); about.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(about, Path.Combine(directory, "about.png"));
        about.Close();
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        var darkSettings = new ChromeDialog(window, "Ustawienia", WithDialogFooter(new SettingsView { DataContext = vm }, "Gotowe", "M4,12 L9,17 21,5", true), 420, 600);
        darkSettings.Show(); darkSettings.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(darkSettings, Path.Combine(directory, "settings-app-dark.png"));
        var darkCombo = darkSettings.GetVisualDescendants().OfType<ComboBox>().First();
        darkCombo.IsDropDownOpen = true; darkSettings.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        if (darkCombo.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.Popup>().First().Child is Control popupChild && TopLevel.GetTopLevel(popupChild) is { } popupRoot)
        { popupRoot.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Capture(popupRoot, Path.Combine(directory, "settings-dropdown.png")); }
        darkCombo.IsDropDownOpen = false; darkSettings.Close();
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        var dialog = new ChromeDialog(window, "Ustawienia", new ToolSettingsView { DataContext = vm, Margin = new Thickness(12) }, 340, Math.Min(650, window.Height * .9));
        dialog.Show(); dialog.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(dialog, Path.Combine(directory, "settings.png"));
        if (dialog.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } settingsScroll)
        {
            settingsScroll.Offset = new Vector(0, settingsScroll.Extent.Height);
            dialog.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Capture(dialog, Path.Combine(directory, "settings-color.png"));
        }
        dialog.Close();
        // Populate custom and recent colours to exercise the full footer and the expanded colour dialog.
        foreach (var hex in new[] { "#FF0000", "#00AA88", "#8844CC", "#FFAA00", "#3366FF", "#AA2244", "#22AA44", "#666666" }) { vm.SetPrimaryHex(hex); vm.AddCustomColor(); }
        foreach (var hex in new[] { "#101010", "#202020", "#303030", "#404040", "#505050", "#606060", "#707070", "#808080", "#909090", "#A0A0A0", "#B0B0B0", "#C0C0C0" }) vm.SelectedColor = Avalonia.Media.Brush.Parse(hex);
        vm.SetPrimaryHex("#399CFF");
        window.Width = 1280; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-1280-filled.png"));
        window.Width = 1240; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-1240-filled.png"));
        var pickerView = new ColorPickerView(Avalonia.Media.Color.Parse("#399CFF"), vm.Palette, vm.CustomColors, vm.RecentColors);
        var pickerActions = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(18, 12, 18, 18) };
        pickerActions.Children.Add(new Button { Content = "Anuluj" });
        pickerActions.Children.Add(new IconButton { Label = "Zastosuj", Glyph = "M4,12 L9,17 21,5", Classes = { "primary" } });
        var pickerBody = new DockPanel();
        DockPanel.SetDock(pickerActions, Dock.Bottom);
        pickerBody.Children.Add(pickerActions);
        pickerBody.Children.Add(new ScrollViewer { Content = new StackPanel { Margin = new Thickness(18, 16, 18, 0), Children = { pickerView } }, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        var colorDialog = new ChromeDialog(window, "Kolor", pickerBody, 380, 740);
        colorDialog.Show(); colorDialog.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(colorDialog, Path.Combine(directory, "color-picker.png"));
        colorDialog.Close();
        var brushes = new Window { Width = 380, Height = 540, Background = Avalonia.Media.Brush.Parse("#31465A"), Content = ToolPickers.Glass(ToolPickers.Brushes(vm, () => { })) };
        brushes.Show(); brushes.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(brushes, Path.Combine(directory, "brushes.png"));
        brushes.Close();
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        window.Width = 1240; window.Height = 820; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        var darkBrushes = new Window { Width = 380, Height = 540, Background = Avalonia.Media.Brush.Parse("#31465A"), Content = ToolPickers.Glass(ToolPickers.Brushes(vm, () => { })) };
        darkBrushes.Show(); darkBrushes.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(darkBrushes, Path.Combine(directory, "brushes-dark.png"));
        darkBrushes.Close();
        if (window.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => Avalonia.Automation.AutomationProperties.GetName(button) == "Menu aplikacji") is { Flyout: MenuFlyout menuFlyout } menuButton)
        {
            menuFlyout.ShowAt(menuButton); Dispatcher.UIThread.RunJobs();
            Thread.Sleep(400); Dispatcher.UIThread.RunJobs();
            if (TopLevel.GetTopLevel(menuFlyout.Popup.Child) is { } menuPopup)
                Capture(menuPopup, Path.Combine(directory, "menu.png"));
            menuFlyout.Hide(); Dispatcher.UIThread.RunJobs();
        }
        window.Width = 1240; window.Height = 560; vm.SelectedTool = vm.Tools.First(t => t.Name == "Figury"); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        var panelScroll = window.GetVisualDescendants().OfType<ToolSettingsView>().First().GetVisualDescendants().OfType<ScrollViewer>().First();
        panelScroll.Classes.Add("scrolling"); panelScroll.Offset = new Vector(0, 40); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "panel-scroll.png"));
        window.Close();
        // The Skia headless backend can crash in native shutdown after a successful capture on Linux.
        Environment.Exit(0);
    }
    private static DockPanel WithDialogFooter(Control view, string label, string glyph, bool primary)
    {
        var button = new IconButton { Label = label, Glyph = glyph, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Margin = new Thickness(16, 0, 16, 16) };
        if (primary) button.Classes.Add("primary");
        var body = new DockPanel();
        DockPanel.SetDock(button, Dock.Bottom);
        body.Children.Add(button);
        body.Children.Add(view);
        return body;
    }

    private static MenuItem MenuItem(string header, string? gesture = null, string? icon = null)
    {
        var item = new MenuItem { Header = header };
        if (gesture is not null) item.InputGesture = Avalonia.Input.KeyGesture.Parse(gesture);
        if (icon is not null)
            item.Icon = new Avalonia.Controls.Shapes.Path
            {
                Data = Avalonia.Media.Geometry.Parse(icon), Width = 16, Height = 16,
                Stretch = Avalonia.Media.Stretch.Uniform, Stroke = Avalonia.Media.Brush.Parse("#CFE3F5"), StrokeThickness = 1.6
            };
        return item;
    }
    private static void CropScaled(SkiaSharp.SKBitmap source, int left, int top, int width, int height, string path, float scale)
    {
        using var crop = new SkiaSharp.SKBitmap((int)(width * scale), (int)(height * scale));
        using (var canvas = new SkiaSharp.SKCanvas(crop))
        {
            canvas.Scale(scale);
            canvas.DrawBitmap(source, -left, -top);
        }
        using var image = SkiaSharp.SKImage.FromBitmap(crop);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        using var output = File.Create(path); data.SaveTo(output);
    }
    private static void Crop(SkiaSharp.SKBitmap source, int left, int top, int width, int height, string path)
    {
        using var crop = new SkiaSharp.SKBitmap(width, height);
        using (var canvas = new SkiaSharp.SKCanvas(crop)) canvas.DrawBitmap(source, -left, -top);
        using var image = SkiaSharp.SKImage.FromBitmap(crop);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        using var output = File.Create(path); data.SaveTo(output);
    }
    private static void Capture(TopLevel window, string path)
    {
        var frame = window.CaptureRenderedFrame() ?? throw new Exception("No rendered frame.");
        using var stream = File.Create(path); frame.Save(stream, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        using (var bitmap = SkiaSharp.SKBitmap.Decode(path))
        {
            Crop(bitmap, 0, Math.Max(0, bitmap.Height - 100), bitmap.Width, 100, path.Replace(".png", "-footer.png"));
            Crop(bitmap, Math.Max(0, bitmap.Width - 290), 50, 290, Math.Min(560, bitmap.Height - 50), path.Replace(".png", "-panel.png"));
            Crop(bitmap, 0, 70, Math.Min(220, bitmap.Width), Math.Min(420, bitmap.Height - 70), path.Replace(".png", "-sidebar.png"));
            CropScaled(bitmap, Math.Max(0, bitmap.Width - 380), 0, 380, Math.Min(52, bitmap.Height), path.Replace(".png", "-titlebar.png"), 3);
        }
        Console.WriteLine("saved " + path);
    }
    sealed class Dialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name) => Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(SaveDecision.Discard);
        public Task ShowErrorAsync(string message) => throw new Exception(message);
    }
}
