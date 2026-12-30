using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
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
        vm.BrushSize = 80; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        window.MouseMove(new Point(600, 390)); Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "cursor-brush.png"));
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Wiadro"); vm.BrushSize = 24; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        window.MouseMove(new Point(640, 420)); Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "cursor-crosshair.png"));
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Tekst"); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        var textOverlay = window.GetVisualDescendants().OfType<TextOverlayLayer>().First();
        var fieldPoint = textOverlay.TranslatePoint(new Point(110, 80), window)!.Value;
        window.MouseDown(fieldPoint, MouseButton.Left); window.MouseUp(fieldPoint, MouseButton.Left); Dispatcher.UIThread.RunJobs();
        window.KeyTextInput("Przykładowy tekst do edycji"); Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); Dispatcher.UIThread.RunJobs();
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "cursor-text.png"));
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); Dispatcher.UIThread.RunJobs();
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Kursor"); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        textOverlay = window.GetVisualDescendants().OfType<TextOverlayLayer>().First();
        var selectPoint = textOverlay.TranslatePoint(new Point(115, 85), window)!.Value;
        window.MouseDown(selectPoint, MouseButton.Left); window.MouseUp(selectPoint, MouseButton.Left); Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "text-kursor.png"));
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak"); vm.BrushSize = 24;
        window.MouseMove(new Point(620, 800)); window.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); Dispatcher.UIThread.RunJobs();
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
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak");
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        vm.LayoutMode = "Compact"; vm.ShowRightSidebar = true;
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-slim.png"));
        foreach (var (tool, file) in new[] { ("Wiadro", "slim-bucket.png"), ("Figury", "slim-shapes.png"), ("Tekst", "slim-text.png"), ("Zaznaczanie", "slim-selection.png"), ("Kadrowanie", "slim-crop.png"), ("Przesuwanie", "slim-move.png"), ("Różdżka", "slim-wand.png") })
        {
            vm.SelectedTool = vm.Tools.First(t => t.Name == tool);
            vm.FillShape = tool == "Figury";
            vm.Bold = tool == "Tekst"; vm.Italic = tool == "Tekst";
            window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Capture(window, Path.Combine(directory, file));
        }
        vm.FillShape = false; vm.Bold = false; vm.Italic = false;
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Figury");
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        var slimShapeButton = window.GetVisualDescendants().OfType<Button>().First(b => b.Tag as string == "Figury" && b.IsEffectivelyVisible);
        var slimShapesFlyout = ToolPickers.Show(slimShapeButton, vm, true, Avalonia.Controls.PlacementMode.LeftEdgeAlignedTop);
        Dispatcher.UIThread.RunJobs(); Thread.Sleep(300); Dispatcher.UIThread.RunJobs();
        if (slimShapesFlyout.Content is Control slimShapeContent && TopLevel.GetTopLevel(slimShapeContent) is { } slimShapeRoot)
        { slimShapeRoot.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Capture(slimShapeRoot, Path.Combine(directory, "slim-shapes-flyout.png")); }
        slimShapesFlyout.Hide(); Dispatcher.UIThread.RunJobs();
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Tekst");
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        var slimFontButton = window.GetVisualDescendants().OfType<Button>().First(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Czcionka");
        if (slimFontButton.Flyout is Flyout slimFontFlyout)
        {
            slimFontFlyout.ShowAt(slimFontButton); Dispatcher.UIThread.RunJobs(); Thread.Sleep(200); Dispatcher.UIThread.RunJobs();
            if (slimFontFlyout.Content is Control slimFontContent && TopLevel.GetTopLevel(slimFontContent) is { } slimFontRoot)
            { slimFontRoot.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Capture(slimFontRoot, Path.Combine(directory, "slim-font-flyout.png")); }
            slimFontFlyout.Hide(); Dispatcher.UIThread.RunJobs();
        }
        vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak");
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-slim-dark.png"));
        Avalonia.Application.Current.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        window.Width = 800; window.Height = 1050; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-compact-slim.png"));
        vm.ShowRightSidebar = false; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(window, Path.Combine(directory, "main-compact.png"));
        Avalonia.Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        var about = new ChromeDialog(window, "O programie", WithDialogFooter(new AboutView(), "Zamknij", "M5,5 L19,19 M19,5 L5,19", false), 760, 520);
        about.Show(); about.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(about, Path.Combine(directory, "about.png"));
        about.Close();
        Avalonia.Application.Current.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        var aboutDark = new ChromeDialog(window, "O programie", WithDialogFooter(new AboutView(), "Zamknij", "M5,5 L19,19 M19,5 L5,19", false), 760, 520);
        aboutDark.Show(); aboutDark.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(aboutDark, Path.Combine(directory, "about-dark.png"));
        aboutDark.Close();
        Avalonia.Application.Current.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        var aboutNarrow = new ChromeDialog(window, "O programie", WithDialogFooter(new AboutView(), "Zamknij", "M5,5 L19,19 M19,5 L5,19", false), 420, 680);
        aboutNarrow.Show(); aboutNarrow.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(aboutNarrow, Path.Combine(directory, "about-narrow.png"));
        aboutNarrow.Close();
        var settingsPopup = new ChromeDialog(window, "Ustawienia", new SettingsView { DataContext = vm }, 420, 660);
        settingsPopup.Show(); settingsPopup.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        Capture(settingsPopup, Path.Combine(directory, "settings-popup.png"));
        settingsPopup.Close();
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
        vm.LayoutMode = "Full"; vm.ShowRightSidebar = true;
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
        var colorDialog = new ChromeDialog(window, "Kolor", pickerBody, 380, 780);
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
            CropScaled(bitmap, Math.Max(0, bitmap.Width - 380), 0, 380, Math.Min(36, bitmap.Height), path.Replace(".png", "-titlebar.png"), 3);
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
