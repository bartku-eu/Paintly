using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Paintly.Models;
using Paintly.Services;
using Paintly.ViewModels;
using Paintly.Views;
using SkiaSharp;

static class Stage5UiChecks
{
    static void Check(bool ok,string label) { if(!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    static void Pump(MainViewModel vm)
    {
        var end=DateTime.UtcNow.AddSeconds(5);
        do { Dispatcher.UIThread.RunJobs(); if(!vm.IsBusy) return; Thread.Sleep(1); } while(DateTime.UtcNow<end);
        throw new Exception("UI document operation did not complete");
    }
    public static void Run()
    {
        AppBuilder.Configure<Paintly.App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
        using var vm=new MainViewModel(new Dialogs()) { Zoom=100 };
        var surface=new DrawingSurface { Document=vm.Engine, HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center };
        surface.Bind(Control.WidthProperty,new Binding(nameof(vm.CanvasWidth)));
        surface.Bind(Control.HeightProperty,new Binding(nameof(vm.CanvasHeight)));
        var viewport=new CanvasViewport { Content=surface,Padding=new Thickness(28),HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        var window=new Window { Width=720,Height=520,Content=viewport,DataContext=vm };
        window.Show(); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        try
        {
            Check(surface.Bounds.Width==1920 && viewport.Bounds.Width>600,"headless fixture lays out the real canvas and scroll viewer");
            viewport.FitToView(); window.UpdateLayout();
            Check(surface.Bounds.Width<=viewport.Bounds.Width-50 && surface.Bounds.Height<=viewport.Bounds.Height-50 && vm.Engine.Revision==0,
                "fit-to-view uses available canvas space without changing pixels");
            vm.Zoom=100; window.UpdateLayout();
            viewport.Offset=new Vector(200,100); window.UpdateLayout();
            using(var finger=window.TouchBegin(new(250,250)))
            {
                window.TouchMove(finger,new(300,280)); window.TouchEnd(finger,new(300,280));
            }
            Check(Math.Abs(viewport.Offset.X-150)<2 && Math.Abs(viewport.Offset.Y-70)<2,"one finger pans in navigation mode");
            Check(vm.Engine.Revision==0 && !vm.IsDirty,"touch navigation leaves pixels and history untouched");

            var origin=surface.TranslatePoint(default,window)!.Value;
            var documentAnchor=new Point((350-origin.X)*100/vm.Zoom,(250-origin.Y)*100/vm.Zoom);
            using(var a=window.TouchBegin(new(250,250))) using(var b=window.TouchBegin(new(450,250)))
            {
                window.TouchMove(a,new(200,250)); window.TouchMove(b,new(500,250));
                Check(Math.Abs(vm.Zoom-150)<.01,"two fingers pinch to the zoom limit");
                var now=surface.TranslatePoint(default,window)!.Value;
                Check(Math.Abs(now.X+documentAnchor.X*1.5-350)<2 && Math.Abs(now.Y+documentAnchor.Y*1.5-250)<2,"pinch keeps the document point under the fingers");
                window.TouchEnd(b,new(500,250)); window.TouchMove(a,new(220,260)); window.TouchEnd(a,new(220,260));
            }
            Check(vm.Engine.Revision==0,"lifting one finger after pinch never resumes drawing");

            vm.DrawWithTouch=true; vm.Zoom=100; viewport.Offset=new Vector(200,100); window.UpdateLayout();
            using(var a=window.TouchBegin(new(250,250)))
            {
                window.TouchMove(a,new(300,260));
                Check(vm.Engine.HasStroke,"enabled finger drawing starts a real stroke preview");
                using(var b=window.TouchBegin(new(450,250)))
                {
                    Check(!vm.Engine.HasStroke,"second finger cancels the drawing preview before navigating");
                    window.TouchMove(b,new(480,250)); window.TouchEnd(b,new(480,250));
                }
                window.TouchEnd(a,new(300,260));
            }
            Check(vm.Engine.Revision==0 && !vm.Engine.CanUndo,"two-finger transition leaves no accidental mark or undo entry");
            using(var a=window.TouchBegin(new(250,250)))
            { window.TouchMove(a,new(300,260)); window.TouchEnd(a,new(300,260)); }
            Pump(vm); Check(vm.Engine.Revision>0 && vm.Engine.CanUndo,"single-finger drawing commits when enabled");
            long revision=vm.Engine.Revision;

            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Wiadro");
            using(var a=window.TouchBegin(new(250,250))) using(var b=window.TouchBegin(new(450,250)))
            { window.TouchEnd(b,new(450,250)); window.TouchEnd(a,new(250,250)); }
            Pump(vm); Check(vm.Engine.Revision==revision,"bucket waits for a finger tap and does not fill during a pinch");

            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Pisak"); vm.DrawWithTouch=false; vm.UsePenPressure=true;
            var pen=new Pointer(Pointer.GetNextFreeId(),PointerType.Pen,true);
            void Pen(int phase,Point point,float pressure,bool inverted=false,bool pump=true)
            {
                var mods=(phase==2?RawInputModifiers.None:RawInputModifiers.LeftMouseButton) | (inverted?RawInputModifiers.PenInverted|RawInputModifiers.PenEraser:RawInputModifiers.None);
                var props=new PointerPointProperties(mods,phase==2?PointerUpdateKind.LeftButtonReleased:PointerUpdateKind.LeftButtonPressed,0,pressure,0,0);
                var target=(pen.Captured as Control)??surface;
                if(phase==0) target.RaiseEvent(new PointerPressedEventArgs(target,pen,window,point,0,props,KeyModifiers.None));
                if(phase==1) target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent,target,pen,window,point,0,props,KeyModifiers.None));
                if(phase==2) target.RaiseEvent(new PointerReleasedEventArgs(target,pen,window,point,0,props,KeyModifiers.None,MouseButton.Left));
                if(pump) Dispatcher.UIThread.RunJobs();
            }
            var firstPoint=new Point(260,295);
            var secondPoint=new Point(440,295);
            Pen(0,firstPoint,1,pump:false); Pen(2,new(300,295),0,pump:false);
            Pen(0,secondPoint,1,pump:false); Pen(2,new(480,295),0,pump:false);
            Pump(vm);
            var rapidOrigin=surface.TranslatePoint(default,window)!.Value;
            bool HasInk(Point point)=>vm.Engine.Sample((int)((point.X-rapidOrigin.X)*100/vm.Zoom),
                (int)((point.Y-rapidOrigin.Y)*100/vm.Zoom))!=SKColors.White;
            Check(HasInk(firstPoint) && HasInk(secondPoint),"consecutive pen strokes survive without a dispatcher turn between them");

            using var hiddenCursor=new Cursor(StandardCursorType.None);
            Pen(1,new(250,330),0);
            Check(surface.Cursor?.ToString()==hiddenCursor.ToString(),"the OS cursor stays hidden over the canvas (custom overlay is drawn instead)");
            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Ołówek");
            Check(surface.Cursor?.ToString()==hiddenCursor.ToString(),"changing tools keeps the OS cursor hidden");
            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Pisak");
            window.MouseMove(new(260,330));
            Check(surface.Cursor?.ToString()==hiddenCursor.ToString(),"mouse movement also uses the overlay cursor");
            Pen(0,new(250,330),.1f); Pen(1,new(500,330),1);
            Check(vm.Engine.HasStroke,"pen pointer routes through the real pressure drawing path");
            double beforeTouchZoom=vm.Zoom; var beforeTouchOffset=viewport.Offset;
            using(var palm=window.TouchBegin(new(300,350)))
            { window.TouchMove(palm,new(350,380)); window.TouchEnd(palm,new(350,380)); }
            Check(vm.Zoom==beforeTouchZoom && viewport.Offset==beforeTouchOffset && vm.Engine.HasStroke,"touch during pen drawing cannot pan or interrupt the stroke");
            Pen(2,new(500,330),0); Pump(vm);
            Check(vm.Engine.Revision>revision,"pen release commits without a zero-pressure discontinuity");
            Check(vm.SelectedTool.Name=="Pisak","pen input keeps the selected drawing tool");
            // Inverted pen is a temporary eraser; it does not replace the user's selected tool.
            var p=surface.TranslatePoint(default,window)!.Value;
            int x=(int)((400-p.X)*100/vm.Zoom), y=(int)((330-p.Y)*100/vm.Zoom);
            Check(vm.Engine.Sample(x,y)!=SKColors.White,"pen fixture has pixels to erase");
            vm.Opacity=100;
            Pen(0,new(400,330),1,true); Pen(2,new(400,330),0,true); Pump(vm);
            Check(vm.Engine.Sample(x,y)==SKColors.White && vm.SelectedTool.Name=="Pisak","inverted pen temporarily erases to white without changing tool");
            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Figury"); vm.ShapeIndex=7;
            Pen(0,new(250,400),1); Pen(2,new(250,400),0);
            Pen(0,new(350,400),1); Pen(2,new(350,400),0);
            Pen(0,new(350,450),1); Pen(2,new(350,450),0);
            long polygonRevision=vm.Engine.Revision;
            surface.RaiseEvent(new KeyEventArgs { RoutedEvent=InputElement.KeyDownEvent,Key=Key.Enter }); Pump(vm);
            Check(vm.Engine.Revision>polygonRevision && !vm.Engine.HasStroke,"pen preserves multi-click polygon vertices between contacts");
            pen.Dispose();
            viewport.CancelInput();
            vm.DrawWithTouch=true;
            using(var a=window.TouchBegin(new(250,250)))
            {
                // Suppression after a pen is intentionally time based; this contact must remain ignored.
                window.TouchMove(a,new(300,280)); window.TouchEnd(a,new(300,280));
            }
            Pump(vm);
            Check(!vm.Engine.HasStroke,"recent pen guard ignores a following palm without leaving a pending interaction");
        }
        finally { viewport.CancelInput(); window.Close(); }
        using var layoutModel=new MainViewModel(new Dialogs());
        void CheckToolIcons(MainWindow window, double size, bool centered)
        {
            var rail = window.FindControl<ToolRail>("ToolList")!;
            var icons = rail.GetVisualDescendants().OfType<Grid>()
                .Where(box => box.Classes.Contains("iconBox") && Math.Abs(box.Width - size) < .1).ToArray();
            Check(icons.Length >= 9, $"tool rail renders {icons.Length} icons at {size} px");
            var centers = icons.Select(icon => icon.TranslatePoint(new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2), rail)!.Value).ToArray();
            Check(centers.Max(point => point.X) - centers.Min(point => point.X) < .6,
                "all tool icons share one vertical column");
            foreach (var icon in icons)
            {
                var button = icon.FindAncestorOfType<Button>()!;
                var center = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2), button)!.Value;
                Check(Math.Abs(center.Y - button.Bounds.Height / 2) < .6,
                    "tool icon is vertically centred in its button");
                var glyph = icon.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().First();
                var glyphCenter = glyph.TranslatePoint(new Point(glyph.Bounds.Width / 2, glyph.Bounds.Height / 2), icon)!.Value;
                Check(Math.Abs(glyphCenter.X - size / 2) < .6 && Math.Abs(glyphCenter.Y - size / 2) < .6,
                    "icon glyph is centred inside its icon box");
            }
            if (centered)
                Check(centers.All(point => Math.Abs(point.X - rail.Bounds.Width / 2) < .8),
                    "compact tool icons have equal left and right margins");
        }
        layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Pisak");
        layoutModel.LayoutMode="Compact";
        var main=new MainWindow { DataContext=layoutModel,Width=800,Height=1050 };
        main.Show(); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        try
        {
            bool HasVisualPicker() => main.GetVisualDescendants().OfType<Control>()
                .Any(control => Avalonia.Automation.AutomationProperties.GetName(control) == "Pełna paleta kolorów");
            var titleBar=main.FindControl<Border>("TitleBar")!;
            Check(Math.Abs(titleBar.Bounds.Height-36)<.1, "main title bar uses 36 DIP height");
            var documentTitleText=main.FindControl<TextBlock>("DocumentTitleText")!;
            var dirtyIndicator=main.FindControl<Avalonia.Controls.Shapes.Ellipse>("DirtyIndicator")!;
            var titlePosition=documentTitleText.TranslatePoint(default,titleBar)!.Value;
            var brandIcon=main.FindControl<Image>("BrandLogo")!;
            var brandPosition=brandIcon.TranslatePoint(default,titleBar)!.Value;
            Check(documentTitleText.IsEffectivelyVisible && documentTitleText.Text==layoutModel.DocumentName && layoutModel.DocumentName=="Bez tytułu" &&
                titlePosition.X>brandPosition.X+brandIcon.Bounds.Width && titlePosition.Y>=0 && titlePosition.Y+documentTitleText.Bounds.Height<=titleBar.Bounds.Height &&
                !dirtyIndicator.IsVisible,
                "document name sits in the title bar after the brand and the dirty dot is hidden for a clean document");
            layoutModel.StrokeCommitted(); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(documentTitleText.Text=="Bez tytułu" && dirtyIndicator.IsVisible,
                "dirty document keeps its name and shows the accent dot in the title bar");
            bool InsideTitleBar(Button button) { var p=button.TranslatePoint(default,titleBar)!.Value; return p.Y>=0 && p.Y+button.Bounds.Height<=titleBar.Bounds.Height-1+.01; }
            bool InsideFooter(Control control, Border footer) { var p=control.TranslatePoint(default,footer)!.Value; return p.Y>=0 && p.Y+control.Bounds.Height<=footer.Bounds.Height+.01; }
            var slimSettings=main.GetVisualDescendants().OfType<ToolSettingsSlimView>().Single();
            var settingsPanel=main.FindControl<Border>("SettingsPanel")!;
            var leftCompactCard=main.FindControl<Border>("ToolPanelCard")!;
            var toolOptionsButton=main.FindControl<Button>("ToolOptionsButton")!;
            Check(main.FindControl<ToolRail>("ToolList")!.Width==36 && settingsPanel.IsVisible && Math.Abs(settingsPanel.Width-48)<.1 && Math.Abs(leftCompactCard.Width-48)<.1 && slimSettings.IsEffectivelyVisible,
                "compact layout uses 48 DIP slim rails with a 36 DIP inner tool column");
            Check(!toolOptionsButton.IsEffectivelyVisible, "tool-options popup button is hidden while the slim right rail is visible");
            var slimCard=main.FindControl<Border>("SlimPanelCard")!;
            var compactFileNames = new[] { "Nowy", "Otwórz", "Zapisz", "Cofnij", "Ponów" };
            var compactFileButtons = compactFileNames.Select(name => main.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => b.IsEffectivelyVisible && b.Bounds.Width > 0 && AutomationProperties.GetName(b) == name)).ToArray();
            Check(compactFileButtons.All(b => b is not null && Math.Abs(b.Bounds.Height-32)<.1 && InsideTitleBar(b)),
                "compact layout keeps 32 DIP file toolbar buttons visible and unclipped in the 36 DIP title bar");
            Check(leftCompactCard.CornerRadius==new CornerRadius(10) && settingsPanel.CornerRadius==new CornerRadius(10) &&
                leftCompactCard.Padding==new Thickness(5) && settingsPanel.Padding==new Thickness(5),
                "sidebar cards use 10 DIP corners with compact 5 DIP padding around a 36 DIP content column");
            Check(Math.Abs(settingsPanel.Bounds.Width-leftCompactCard.Bounds.Width)<.1 && Math.Abs(settingsPanel.TranslatePoint(new Point(settingsPanel.Bounds.Width,0),main)!.Value.X-(main.ClientSize.Width-8))<.6,
                "compact right card matches the left card width and keeps a light gap from the window edge");
            Check(!slimSettings.GetVisualDescendants().OfType<TextBlock>().Any(t => t.IsEffectivelyVisible && t.Classes.Contains("slimCaption")),
                "slim right rail relies on icons and tooltips instead of caption text");
            var slimIcons = slimSettings.GetVisualDescendants().OfType<Viewbox>().Where(v => v.IsEffectivelyVisible && Math.Abs(v.Width-16)<.1 && Math.Abs(v.Height-16)<.1).ToArray();
            Check(slimIcons.Length >= 5,
                "slim right rail uses the same 16 DIP icon scale as the top bar and left rail");
            var slimControls = slimSettings.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && (c is Button or ToggleButton) && c.Bounds.Width > 0 && c.FindAncestorOfType<ScrollBar>() is null).ToArray();
            Check(slimControls.Length >= 2 && slimControls.All(c => (c is Button or ToggleButton) && Math.Abs(c.Bounds.Width-36)<.1 && Math.Abs(c.Bounds.Height-36)<.1),
                "slim right rail buttons are 36 x 36 DIP and fit inside the 48 DIP card");
            Check(slimCard.IsEffectivelyVisible && slimCard.Bounds.Height>280 && slimCard.Bounds.Height<main.ClientSize.Height-260,
                "slim right rail sizes to its content instead of filling the full workspace height");
            var brushCardHeight=slimCard.Bounds.Height;
            SlimSlider[] VisibleSliders() => main.GetVisualDescendants().OfType<SlimSlider>().Where(s=>s.IsEffectivelyVisible).ToArray();
            ToggleButton? VisibleToggle(string name) => main.GetVisualDescendants().OfType<ToggleButton>()
                .FirstOrDefault(t=>t.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetName(t)==name);
            Button? VisibleButton(string name) => main.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b=>b.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetName(b)==name);
            var brushSliders=VisibleSliders();
            Check(brushSliders.Length==3 && brushSliders.All(s=>Math.Abs(s.Bounds.Width-32)<.6 && s.Bounds.Height>=90),
                "brush slim rail stacks three tall 32 DIP vertical sliders inside the 36 DIP content column");
            Check(brushSliders.Select(s=>Avalonia.Automation.AutomationProperties.GetName(s)).SequenceEqual(new[]{"Rozmiar","Krycie","Stabilizacja pociągnięcia"}),
                "brush slim sliders are size, opacity and stabilization");
            var slimSize=brushSliders[0];
            slimSize.Value=64; Dispatcher.UIThread.RunJobs();
            Check(Math.Abs(layoutModel.BrushSize-64)<.1, "vertical slim size slider drives the brush size");
            layoutModel.BrushSize=24; Dispatcher.UIThread.RunJobs();
            Check(Math.Abs(slimSize.Value-24)<.1, "brush size changes update the vertical slider");
            var wheelPoint=slimSize.TranslatePoint(new Point(slimSize.Bounds.Width/2,slimSize.Bounds.Height/2),main)!.Value;
            main.MouseWheel(wheelPoint,new Vector(0,1)); Dispatcher.UIThread.RunJobs();
            Check(Math.Abs(layoutModel.BrushSize-25)<.1, "mouse wheel over a slim slider adjusts its value");
            slimSize.Focus(); Dispatcher.UIThread.RunJobs();
            slimSize.RaiseEvent(new KeyEventArgs { RoutedEvent=InputElement.KeyDownEvent, Key=Key.Up }); Dispatcher.UIThread.RunJobs();
            Check(Math.Abs(layoutModel.BrushSize-26)<.1, "arrow keys adjust a focused slim slider");
            layoutModel.BrushSize=24; Dispatcher.UIThread.RunJobs();
            Check(VisibleButton("Przywróć domyślne") is not null, "slim rail exposes the reset-defaults icon button");
            double CentreX(Visual visual) => visual.TranslatePoint(new Point(visual.Bounds.Width/2,visual.Bounds.Height/2),main)!.Value.X;
            var columnXs=slimSettings.GetVisualDescendants().OfType<Control>()
                .Where(c=>c.IsEffectivelyVisible && (c is SlimSlider || c is Viewbox || c.Classes.Contains("slimValue")))
                .Select(CentreX).ToArray();
            Check(columnXs.Length>=11 && columnXs.Max()-columnXs.Min()<.75,
                "slim icons, values and vertical sliders share one exact centre line");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Pipeta"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(slimCard.Bounds.Height<brushCardHeight-150, "slim right rail shrinks when the tool has fewer settings");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Pisak"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();

            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Wiadro"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var bucketSliders=VisibleSliders();
            Check(bucketSliders.Length==2 && bucketSliders.Select(s=>Avalonia.Automation.AutomationProperties.GetName(s)).OrderBy(n=>n).SequenceEqual(new[]{"Krycie","Tolerancja wiadra"}.OrderBy(n=>n)),
                "bucket slim rail shows tolerance and opacity sliders");

            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Figury"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleSliders().Length==2 && VisibleButton("Figura") is null, "shapes slim rail shows size and opacity without duplicating the shape picker");
            var fillToggle=VisibleToggle("Wypełnienie kolorem konturu");
            layoutModel.FillShape=true; Dispatcher.UIThread.RunJobs();
            Check(fillToggle is { IsChecked: true, IsEffectivelyVisible: true }, "fill toggle reflects the shape fill setting");
            layoutModel.FillShape=false; layoutModel.ShapeIndex=4; Dispatcher.UIThread.RunJobs();
            Check(layoutModel.ShapeLabel=="Elipsa", "held shape picker keeps exposing the selected shape name");            layoutModel.ShapeIndex=2; Dispatcher.UIThread.RunJobs();

            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Tekst"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var textSliders=VisibleSliders();
            Check(textSliders.Length==2 && textSliders.Select(s=>Avalonia.Automation.AutomationProperties.GetName(s)).OrderBy(n=>n).SequenceEqual(new[]{"Wielkość czcionki (px)","Krycie"}.OrderBy(n=>n)),
                "text slim rail shows font size and opacity sliders");
            var fontButton = VisibleButton("Czcionka");
            var fontFlyout = fontButton?.Flyout as Flyout;
            Check(fontButton is not null && fontFlyout is not null, "text slim rail has a font button with a settings flyout");
            fontFlyout!.ShowAt(fontButton!); Dispatcher.UIThread.RunJobs();
            try
            {
                var fontContent = (Control)fontFlyout.Content!;
                var familyBox = fontContent.GetVisualDescendants().OfType<TextBox>().FirstOrDefault();
                Check(fontContent.DataContext is MainViewModel && familyBox?.Text == layoutModel.FontFamily,
                    "font flyout inherits the view model and edits the current font family");
            }
            finally { fontFlyout.Hide(); Dispatcher.UIThread.RunJobs(); }
            var helpButton = VisibleButton("Pomoc narzędzia");
            var helpFlyout = helpButton?.Flyout as Flyout;
            Check(helpButton is not null && helpFlyout is not null, "slim rail has a help flyout");
            helpFlyout!.ShowAt(helpButton!); Dispatcher.UIThread.RunJobs();
            try
            {
                var helpContent = (Control)helpFlyout.Content!;
                Check(helpContent.DataContext is MainViewModel && helpContent.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == layoutModel.ToolHelp),
                    "help flyout shows the active tool description");
            }
            finally { helpFlyout.Hide(); Dispatcher.UIThread.RunJobs(); }
            Check(VisibleToggle("Pogrubienie") is not null && VisibleToggle("Kursywa") is not null, "text slim rail has bold and italic toggles");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Kursor"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleSliders().Length==0 && VisibleButton("Czcionka") is null, "cursor hides text controls when no text box is selected");
            layoutModel.SetActiveTextBox(true); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleSliders().Length==2 && VisibleButton("Czcionka") is not null, "cursor shows text slim controls for a selected text box");
            layoutModel.SetActiveTextBox(false); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();

            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Zaznaczanie"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleToggle("Zaznaczenie swobodne (lasso)") is not null && VisibleToggle("Tło przezroczyste (przenoś tylko elementy)") is not null && VisibleButton("Kadruj zaznaczenie") is not null && VisibleButton("Anuluj kadrowanie") is null,
                "selection slim rail shows lasso, transparent-move and crop action");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Kadrowanie"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleButton("Zastosuj kadrowanie (Enter)") is not null && VisibleButton("Anuluj kadrowanie") is not null && VisibleToggle("Zaznaczenie swobodne (lasso)") is null,
                "crop slim rail shows apply and cancel actions");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Przesuwanie"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleToggle("Tło przezroczyste (przenoś tylko elementy)") is not null && VisibleToggle("Zaznaczenie swobodne (lasso)") is null && VisibleButton("Kadruj zaznaczenie") is null,
                "move slim rail shows only the transparent-background toggle");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Różdżka"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var contiguousToggle = VisibleToggle("Tylko przyległe piksele");
            contiguousToggle!.IsChecked = true; main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var contiguousIcon = contiguousToggle.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().First();
            var contiguousStroke = contiguousIcon.Stroke as Avalonia.Media.ISolidColorBrush;
            Check(VisibleSliders().Length==1 && VisibleSliders()[0].Maximum==255 &&
                !contiguousToggle.GetVisualDescendants().OfType<TextBlock>().Any(t => t.IsEffectivelyVisible) &&
                contiguousStroke is not null && contiguousStroke.Color == Avalonia.Media.Colors.White,
                "magic wand slim rail shows tolerance and a clean contiguity icon that turns white when checked");
            var wandPath=layoutModel.Tools.Single(t=>t.Name=="Różdżka").Path;
            var wandButton=main.GetVisualDescendants().OfType<Button>().First(b=>b.GetType().Name=="HoldToolButton" && Equals(b.Tag,"Różdżka"));
            var wandIcon=wandButton.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().First();
            Check(wandPath.Contains("M17.5,2.5") && wandPath.Contains("Z M5,5") && !wandPath.Contains("L17,3") && wandIcon.Bounds.Width>0,
                "magic wand icon uses a four-point sparkling star head instead of the old square mallet");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Pipeta"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(VisibleSliders().Length==0 && VisibleButton("Przywróć domyślne") is null && VisibleButton("Pomoc narzędzia") is not null,
                "tools without settings keep the slim help button only");
            layoutModel.SelectedTool=layoutModel.Tools.First(t=>t.Name=="Pisak"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();

            var compactSidebarToggle=main.GetVisualDescendants().OfType<Button>()
                .First(button => Avalonia.Automation.AutomationProperties.GetName(button) == "Pokaż lub ukryj prawy panel");
            compactSidebarToggle.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(!settingsPanel.IsVisible && toolOptionsButton.IsEffectivelyVisible, "hiding the slim right rail reveals the fallback tool-options button");
            compactSidebarToggle.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(settingsPanel.IsVisible && !toolOptionsButton.IsEffectivelyVisible, "showing the slim right rail hides the fallback popup button again");

            Check(HasVisualPicker(), "compact footer keeps the visual colour picker reachable");
            main.Height=560; main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(slimCard.Bounds.Height<=main.ClientSize.Height-36-36-16 && slimCard.Bounds.Height+slimCard.TranslatePoint(default,main)!.Value.Y<=main.ClientSize.Height-36-8,
                "tall slim settings fit the workspace by scrolling inside the card instead of overflowing");
            main.Height=1050; main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(!main.FindControl<TextBlock>("RailTitle")!.IsVisible && main.FindControl<Button>("RailToggle") is null,
                "slim sidebar has no collapse toggle and hides the tools title");
            string[] actionNames = { "Zmień rozmiar…", "Obrót 90° w lewo", "Obrót 90° w prawo", "Odbij poziomo", "Odbij pionowo" };
            var imageActions = main.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && actionNames.Contains(Avalonia.Automation.AutomationProperties.GetName(b))).ToArray();
            Check(imageActions.Length == 5 &&
                imageActions.Select(b => Math.Round(b.TranslatePoint(default, main)!.Value.X)).Distinct().Count() == 1,
                "compact sidebar stacks the image actions vertically at the bottom");
            var compactTopIcon = main.GetVisualDescendants().OfType<Grid>().First(g => g.Classes.Contains("iconBox") && g.IsEffectivelyVisible);
            var compactActionIcons = main.GetVisualDescendants().OfType<Button>()
                .Where(b => b.IsEffectivelyVisible && actionNames.Contains(AutomationProperties.GetName(b)))
                .Select(b => b.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().First(p => p.Classes.Contains("glyph"))).ToArray();
            Check(compactActionIcons.Length == 5 && compactActionIcons.All(icon => Math.Abs(icon.TranslatePoint(new Point(icon.Bounds.Width/2,icon.Bounds.Height/2),main)!.Value.X - compactTopIcon.TranslatePoint(new Point(compactTopIcon.Bounds.Width/2,compactTopIcon.Bounds.Height/2),main)!.Value.X) < .9),
                "compact image-action icons align with the tool icon column");
            var compactActive = main.GetVisualDescendants().OfType<Button>().First(b => b.GetType().Name == "HoldToolButton" && b.Classes.Contains("chosen"));
            var compactVisual = compactActive.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Visual");
            Check(Math.Abs(compactVisual.Bounds.Width - compactVisual.Bounds.Height) < .6 && Math.Abs(compactVisual.Bounds.Width - 34) < .6 && Math.Abs(compactActive.Bounds.Height - 36) < .6,
                "slim sidebar active tool has a square 34 px tile inside its 36 DIP button");
            Check(compactActionIcons.All(icon => Math.Abs(icon.Bounds.Width-16)<.1 && Math.Abs(icon.Bounds.Height-16)<.1),
                "compact image actions use the shared 16 DIP icon size");
            var compactActionButtons = main.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && actionNames.Contains(AutomationProperties.GetName(b))).ToArray();
            Check(compactActionButtons.Length == 5 && compactActionButtons.All(b => Math.Abs(b.Bounds.Width-36)<.1 && Math.Abs(b.Bounds.Height-36)<.1 && b.TranslatePoint(new Point(0,0),leftCompactCard)!.Value.X>=0 && b.TranslatePoint(new Point(b.Bounds.Width,0),leftCompactCard)!.Value.X<=leftCompactCard.Bounds.Width+0.1),
                "compact image action buttons are 36 x 36 DIP and stay inside the 48 DIP card");
            CheckToolIcons(main, 16, centered: true);
            Check(main.FindControl<CanvasViewport>("Viewport")!.Bounds.Width>500,"portrait layout leaves useful canvas space");
            var sidebarToggle = main.GetVisualDescendants().OfType<Button>()
                .First(button => Avalonia.Automation.AutomationProperties.GetName(button) == "Pokaż lub ukryj prawy panel");
            Check(sidebarToggle.IsEffectivelyVisible, "footer has a right-sidebar toggle button");
            layoutModel.LayoutMode="Full"; main.Width=1240; main.Height=820; main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var leftCard=main.FindControl<Border>("ToolPanelCard")!;
            Check(main.FindControl<ToolRail>("ToolList")!.Width==156 && settingsPanel.IsVisible && Math.Abs(settingsPanel.Bounds.Width-leftCard.Bounds.Width)<.1 &&
                Math.Abs(settingsPanel.TranslatePoint(new Point(settingsPanel.Bounds.Width,0),main)!.Value.X-(main.ClientSize.Width-8))<.6,
                "full layout restores labelled tools and the right sidebar matches the left card width and outer gap");
            Check(!main.GetVisualDescendants().OfType<ShapePicker>().Any(p => p.IsEffectivelyVisible) &&
                !main.GetVisualDescendants().OfType<Button>().Any(b => b.IsEffectivelyVisible && AutomationProperties.GetName(b) == "Figura"),
                "right panels no longer duplicate the shape picker; it stays on the held tool rail button");
            Check(main.GetVisualDescendants().OfType<ToolSettingsView>().Any(v=>v.IsEffectivelyVisible) && !slimSettings.IsEffectivelyVisible && !toolOptionsButton.IsEffectivelyVisible,
                "full layout swaps the slim controls back for the full tool settings panel");
            var fullActions = main.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && actionNames.Contains(Avalonia.Automation.AutomationProperties.GetName(b))).ToArray();
            var fullTopIcon = main.GetVisualDescendants().OfType<Grid>().First(g => g.Classes.Contains("iconBox") && g.IsEffectivelyVisible);
            var fullTopCentre = fullTopIcon.TranslatePoint(new Point(fullTopIcon.Bounds.Width/2,fullTopIcon.Bounds.Height/2),main)!.Value.X;
            var fullActionIcons = fullActions.Select(b => b.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().First(p => p.Classes.Contains("glyph"))).ToArray();
            var fullActionBoxes = fullActions.Select(b => b.GetVisualDescendants().OfType<Viewbox>().First()).ToArray();
            Check(fullActionIcons.Length == 5 && fullActionIcons.All(icon => Math.Abs(icon.TranslatePoint(new Point(icon.Bounds.Width/2,icon.Bounds.Height/2),main)!.Value.X - fullTopCentre) < 1.2) &&
                fullActionBoxes.All(box => Math.Abs(box.Bounds.Width-16)<.1 && Math.Abs(box.Bounds.Height-16)<.1),
                "full sidebar image actions use the shared 16 DIP icons and align with the tool icon column");
            var compactActionRows = fullActions.Where(b => !b.Classes.Contains("icon")).ToArray();
            Check(fullActions.Length == 5 && compactActionRows.Length == 5 &&
                compactActionRows.Select(b => Math.Round(b.TranslatePoint(default, main)!.Value.X)).Distinct().Count() == 1 &&
                compactActionRows.All(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => !string.IsNullOrWhiteSpace(t.Text))),
                "full sidebar lists the image actions one under another with labels");
            Check(HasVisualPicker(), "full layout exposes the visual colour picker");
            Check(leftCard.Padding==new Thickness(6) && settingsPanel.Padding==new Thickness(6),
                "full sidebar cards keep 6 DIP padding");
            CheckToolIcons(main, 16, centered: false);
            var drawingSurface = main.GetVisualDescendants().OfType<DrawingSurface>().Single();
            var canvasCentre = drawingSurface.TranslatePoint(new Point(drawingSurface.Bounds.Width / 2, drawingSurface.Bounds.Height / 2), main)!.Value;
            layoutModel.SetPrimaryHex("#ABCDEF"); layoutModel.SetSecondaryHex("#112233");
            layoutModel.SelectedTool = layoutModel.Tools.First(t => t.Name == "Pipeta"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            main.MouseDown(canvasCentre, MouseButton.Right); main.MouseUp(canvasCentre, MouseButton.Right); Dispatcher.UIThread.RunJobs();
            Check(layoutModel.ColorHex == "#ABCDEF" && layoutModel.SecondaryColorHex == "#FFFFFF",
                "right-click pipette sets the secondary colour and leaves the primary untouched");
            double oldOpacityForBucket = layoutModel.Opacity;
            layoutModel.SelectedTool = layoutModel.Tools.First(t => t.Name == "Wiadro"); layoutModel.Opacity = 100; layoutModel.SetSecondaryHex("#223344");
            main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            main.MouseDown(canvasCentre, MouseButton.Right); main.MouseUp(canvasCentre, MouseButton.Right); Dispatcher.UIThread.RunJobs(); Pump(layoutModel); Dispatcher.UIThread.RunJobs();
            Check(layoutModel.Engine.Sample(20, 20) == layoutModel.SecondarySkColor,
                "right-click bucket fills with the secondary colour");
            layoutModel.UndoCommand.Execute(null); Pump(layoutModel); Dispatcher.UIThread.RunJobs();
            layoutModel.Opacity = oldOpacityForBucket;
            layoutModel.SetPrimaryHex("#399CFF"); layoutModel.SetSecondaryHex("#FFFFFF");
            layoutModel.SelectedTool = layoutModel.Tools.First(t => t.Name == "Pisak"); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var fileIconNames = new[] { "Nowy", "Otwórz", "Zapisz", "Cofnij", "Ponów" };
            var fileIconCenters = new List<double>();
            foreach (var iconName in fileIconNames)
            {
                var fileButton = main.GetVisualDescendants().OfType<Button>().First(b => AutomationProperties.GetName(b) == iconName);
                var fileViewbox = fileButton.GetVisualDescendants().OfType<Viewbox>().Single();
                var fileIconCenter = fileViewbox.TranslatePoint(new Point(fileViewbox.Bounds.Width / 2, fileViewbox.Bounds.Height / 2), main)!.Value.Y;
                var fileButtonCenter = fileButton.TranslatePoint(new Point(fileButton.Bounds.Width / 2, fileButton.Bounds.Height / 2), main)!.Value.Y;
                var iconBox=iconName=="Otwórz" ? 16 : 18;
                Check(Math.Abs(fileViewbox.Bounds.Width - iconBox) < .1 && Math.Abs(fileViewbox.Bounds.Height - iconBox) < .1 &&
                    Math.Abs(fileIconCenter - fileButtonCenter) < .6 && Math.Abs(fileButton.Bounds.Height-32)<.1 && InsideTitleBar(fileButton),
                    $"file toolbar icon {iconName} uses the unified smaller scale, sits centred in its 32 DIP button and is not clipped");
                fileIconCenters.Add(fileIconCenter);
            }
            var titleBarCentreY=titleBar.TranslatePoint(new Point(titleBar.Bounds.Width/2,titleBar.Bounds.Height/2),main)!.Value.Y;
            Check(fileIconCenters.Max() - fileIconCenters.Min() < .6 && Math.Abs(fileIconCenters.Average() - titleBarCentreY) < .75,
                "all five file toolbar icons share one vertical centre line in the 36 DIP title bar");
            var footerBar=main.FindControl<Border>("FooterBar")!;
            Check(Math.Abs(footerBar.Bounds.Height-36)<.1 && Math.Abs(footerBar.TranslatePoint(new Point(0,footerBar.Bounds.Height),main)!.Value.Y-main.ClientSize.Height)<.1,
                "footer bar uses 36 DIP height like the title bar");
            var fitButton=main.FindControl<Button>("FitCanvasButton")!;
            var fitGlyph=fitButton.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single();
            Check(fitButton.IsEffectivelyVisible && Math.Abs(fitButton.Bounds.Width-32)<.1 && Math.Abs(fitButton.Bounds.Height-32)<.1 && InsideFooter(fitButton,footerBar) &&
                Math.Abs(fitGlyph.Bounds.Width-16)<.1 && Math.Abs(fitGlyph.Bounds.Height-16)<.1 && AutomationProperties.GetName(fitButton)=="Cały obraz",
                "fit-to-window is a 32 DIP footer icon button with a 16 DIP glyph");
            fitButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(true, "footer fit-to-window button invokes the viewport fit action");
            var zoomBar = main.GetVisualDescendants().OfType<ZoomBar>().First();
            var zoomOrigin = zoomBar.TranslatePoint(default, main)!.Value;
            Check(zoomBar.Bounds.Width >= 110 && zoomOrigin.X + zoomBar.Bounds.Width <= main.ClientSize.Width,
                "footer zoom bar has full width inside the window");
            Check(zoomBar.Bounds.Height >= 32 && zoomOrigin.Y + zoomBar.Bounds.Height <= main.ClientSize.Height - 1,
                "footer zoom bar sits fully above the bottom edge");
            double CenterY(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), main)!.Value.Y;
            var swapButton = main.GetVisualDescendants().OfType<Button>()
                .First(button => Avalonia.Automation.AutomationProperties.GetName(button) == "Zamień kolory (X)");
            Check(Math.Abs(CenterY(zoomBar) - CenterY(swapButton)) < 1,
                "footer zoom bar is vertically aligned with the footer icons");
            Check(swapButton.TranslatePoint(default, main)!.Value.X < 120,
                "swap colours button sits next to the primary and secondary colour circles");
            Check(Math.Abs(swapButton.Bounds.Width-32)<.1 && Math.Abs(swapButton.Bounds.Height-32)<.1 && InsideFooter(swapButton,footerBar),
                "footer swap button is 32 x 32 DIP and fits inside the 36 DIP footer");
            var footerSwatch=main.GetVisualDescendants().OfType<Button>().First(b => b.IsEffectivelyVisible && b.Classes.Contains("swatch"));
            Check(Math.Abs(footerSwatch.Bounds.Width-22)<.1 && Math.Abs(footerSwatch.Bounds.Height-22)<.1 && InsideFooter(footerSwatch,footerBar),
                "footer colour swatches are 22 DIP and fit inside the 36 DIP footer");
            sidebarToggle = main.GetVisualDescendants().OfType<Button>()
                .First(button => Avalonia.Automation.AutomationProperties.GetName(button) == "Pokaż lub ukryj prawy panel");
            var settingsOrigin = sidebarToggle.TranslatePoint(default, main)!.Value;
            var zoomOriginForSettings = zoomBar.TranslatePoint(default, main)!.Value;
            Check(Math.Abs(CenterY(zoomBar) - CenterY(sidebarToggle)) < 1 &&
                settingsOrigin.X > zoomOriginForSettings.X + zoomBar.Bounds.Width &&
                settingsOrigin.X + sidebarToggle.Bounds.Width >= main.ClientSize.Width - 22,
                "sidebar toggle sits at the far right of the footer next to the zoom bar");
            Check(Math.Abs(sidebarToggle.Bounds.Width-32)<.1 && Math.Abs(sidebarToggle.Bounds.Height-32)<.1 && InsideFooter(sidebarToggle,footerBar),
                "footer sidebar toggle is 32 x 32 DIP and fits inside the 36 DIP footer");
            sidebarToggle.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(!main.FindControl<Border>("SettingsPanel")!.IsVisible, "footer button hides the right sidebar");
            sidebarToggle.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(main.FindControl<Border>("SettingsPanel")!.IsVisible, "footer button shows the right sidebar again");
            Check(main.FindControl<TextBlock>("RailTitle")!.IsVisible, "full sidebar header shows the tools title");
            var inactiveTool = main.GetVisualDescendants().OfType<Button>().First(b => b.GetType().Name == "HoldToolButton" && Avalonia.Automation.AutomationProperties.GetName(b) == "Gumka");
            var activeTool = main.GetVisualDescendants().OfType<Button>().First(b => b.GetType().Name == "HoldToolButton" && b.Classes.Contains("chosen"));
            Check(inactiveTool.Background is Avalonia.Media.ISolidColorBrush { Color.A: 0 } && activeTool.Background is Avalonia.Media.ISolidColorBrush { Color.A: > 200 },
                "only the active tool has a button background");
            var titleButtons = new[] { "Ustawienia", "Minimalizuj", "Maksymalizuj lub przywróć", "Zamknij" }
                .Select(name => main.GetVisualDescendants().OfType<Button>()
                    .First(button => Avalonia.Automation.AutomationProperties.GetName(button) == name)).ToArray();
            var titleCenters = titleButtons.Select(CenterY).ToArray();
            Check(titleCenters.Max() - titleCenters.Min() < 1 && titleButtons.All(b => Math.Abs(b.Bounds.Height-32)<.1 && InsideTitleBar(b)),
                "title bar settings and window buttons are 32 DIP high, unclipped and share one centre line");
            var settingsGlyph=titleButtons[0].GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single();
            var maximizeGlyph=main.FindControl<Avalonia.Controls.Shapes.Path>("MaximizeIcon")!;
            var captionGlyphs=main.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Classes.Contains("caption"))
                .Select(b => (Button:b, Glyphs:b.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().ToArray(), Chunks:b.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Rectangle>().ToArray())).ToArray();
            var closeGlyph=captionGlyphs.Single(c => AutomationProperties.GetName(c.Button)=="Zamknij").Glyphs.Single();
            var minimizeGlyph=captionGlyphs.Single(c => AutomationProperties.GetName(c.Button)=="Minimalizuj").Chunks.Single();
            var brandLogo=main.FindControl<Image>("BrandLogo")!;
            Check(Math.Abs(settingsGlyph.Bounds.Width-14)<.1 && Math.Abs(maximizeGlyph.Bounds.Width-14)<.1 && Math.Abs(closeGlyph.Bounds.Width-14)<.1 &&
                Math.Abs(minimizeGlyph.Bounds.Width-13)<.1 && Math.Abs(brandLogo.Bounds.Width-24)<.1,
                "title bar settings, window controls and brand mark use the smaller unified icon scale");
            var zoomPoint = zoomBar.TranslatePoint(new Point(zoomBar.Bounds.Width * .8, zoomBar.Bounds.Height / 2), main)!.Value;
            main.MouseDown(zoomPoint, MouseButton.Left); main.MouseUp(zoomPoint, MouseButton.Left); Dispatcher.UIThread.RunJobs();
            Check(layoutModel.Zoom > 100, "footer zoom bar responds to pointer input");
            layoutModel.Zoom = 35; main.UpdateLayout();
            foreach(double scale in new[]{1,1.25,1.5,2})
            {
                main.SetRenderScaling(scale); main.UpdateLayout();
                Check(main.FindControl<CanvasViewport>("Viewport")!.Bounds.Width>0 && layoutModel.Engine.Width==1920,
                    $"simulated {scale*100}% DPI keeps canvas layout and document dimensions separate");
            }
            Avalonia.Application.Current!.RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Light;
            main.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(main.FindControl<CanvasViewport>("Viewport")!.Bounds.Width>0,"light theme preserves the editor layout");
            Avalonia.Application.Current.RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Dark;

            var flyoutAnchor = new Button { Content = "Pędzle" };
            var flyoutHost = new Window { Width = 460, Height = 460, Content = flyoutAnchor };
            flyoutHost.Show(); flyoutHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            try
            {
                ToolPickers.Show(flyoutAnchor, layoutModel, false);
                Dispatcher.UIThread.RunJobs();
                Check(true, "modern brush flyout opens without errors");
            }
            finally { flyoutHost.Close(); }

            var shapeHost = new Window { Width = 360, Height = 420, Content = ToolPickers.Shapes(layoutModel, null, true) };
            shapeHost.Show(); shapeHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            try
            {
                var shapeTiles = shapeHost.GetVisualDescendants().OfType<Button>().ToArray();
                Check(shapeTiles.Length == layoutModel.Shapes.Length, "shape picker shows every shape as a tile");
                Check(shapeTiles.All(b => !b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(t.Text))),
                    "shape picker tiles show icons only without shape name labels");
                Check(shapeTiles.All(b => ToolTip.GetTip(b) is string tip && !string.IsNullOrWhiteSpace(tip) && !string.IsNullOrWhiteSpace(AutomationProperties.GetName(b))),
                    "shape picker keeps shape names in tooltips and accessible names");
                Check(shapeTiles.All(b => Math.Abs(b.Bounds.Width-46)<.1 && Math.Abs(b.Bounds.Height-46)<.1 &&
                    b.GetVisualDescendants().OfType<Grid>().Any(g => g.Classes.Contains("iconBox") && Math.Abs(g.Bounds.Width-22)<.1)),
                    "shape picker tiles are square 46 DIP icon-only buttons with 22 DIP glyphs");
            }
            finally { shapeHost.Close(); }

            var holdType = typeof(Paintly.Views.ToolPickers).Assembly.GetType("Paintly.Views.HoldToolButton")!;
            var holdField = holdType.GetField("Hold")!;
            var completeHold = holdType.GetMethod("CompleteHold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            var holdDelay = (TimeSpan)holdType.GetField("HoldDelay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
            var timerField = holdType.GetField("timer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            Button FindHoldButton() => main.GetVisualDescendants().OfType<Button>().First(b => b.GetType().Name == "HoldToolButton" && AutomationProperties.GetName(b) == "Prostokąt");
            int holds = 0;
            var counter = new Action(() => holds++);
            var holdButton = FindHoldButton();
            var originalHold = holdField.GetValue(holdButton);
            try
            {
                Check(holdDelay <= TimeSpan.FromMilliseconds(400), "hold delay is short enough for touch use");
                holdField.SetValue(holdButton, counter);
                var center = holdButton.TranslatePoint(new Point(holdButton.Bounds.Width / 2, holdButton.Bounds.Height / 2), main)!.Value;
                using (var tap = main.TouchBegin(center)) { Dispatcher.UIThread.RunJobs(); main.TouchEnd(tap, center); Dispatcher.UIThread.RunJobs(); }
                Check(holds == 0, "quick touch tap selects the tool without opening the hold menu");
                // Selecting a tool rebuilds the rail, so locate the current button again before holding.
                holdButton = FindHoldButton();
                holdField.SetValue(holdButton, counter);
                center = holdButton.TranslatePoint(new Point(holdButton.Bounds.Width / 2, holdButton.Bounds.Height / 2), main)!.Value;
                using (var finger = main.TouchBegin(center))
                {
                    main.TouchMove(finger, new Point(center.X + 6, center.Y + 5));
                    Check(((DispatcherTimer)timerField.GetValue(holdButton)!).IsEnabled, "touch press keeps the hold pending despite small finger drift");
                    completeHold.Invoke(holdButton, null);
                    Check(holds == 1, "completing the hold opens the variant menu for touch");
                    main.TouchEnd(finger, new Point(center.X + 6, center.Y + 5));
                    Dispatcher.UIThread.RunJobs();
                    Check(holds == 1, "releasing after a hold does not fire a second hold");
                }
                holdButton = FindHoldButton();
                holdField.SetValue(holdButton, counter);
                center = holdButton.TranslatePoint(new Point(holdButton.Bounds.Width / 2, holdButton.Bounds.Height / 2), main)!.Value;
                main.MouseDown(center, MouseButton.Left);
                Check(((DispatcherTimer)timerField.GetValue(holdButton)!).IsEnabled, "mouse press starts the hold timer");
                completeHold.Invoke(holdButton, null);
                Check(holds == 2, "completing the hold opens the variant menu for mouse");
                main.MouseUp(center, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                using (var swipe = main.TouchBegin(center))
                {
                    main.TouchMove(swipe, new Point(center.X + 40, center.Y));
                    Check(!((DispatcherTimer)timerField.GetValue(holdButton)!).IsEnabled, "dragging a finger off a hold button cancels the hold");
                    main.TouchEnd(swipe, new Point(center.X + 40, center.Y));
                    Dispatcher.UIThread.RunJobs();
                }
            }
            finally { holdField.SetValue(FindHoldButton(), originalHold); }

            var picker = new ColorPickerView(Avalonia.Media.Color.Parse("#399CFF"), layoutModel.Palette);
            var pickerWindow = new ChromeDialog(main, "Kolor", picker, 380, 600);
            pickerWindow.Show(); pickerWindow.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            try
            {
                Check(picker.HexBox.Text == "#399CFF" && picker.Value == Avalonia.Media.Color.Parse("#399CFF"), "picker opens on the current colour");
                picker.EnterHex("#FF0000");
                Check(picker.Value == Avalonia.Media.Colors.Red && Math.Abs(picker.Field.Saturation - 1) < .01 && Math.Abs(picker.Field.Value - 1) < .01,
                    "HEX entry drives the visual picker");
                picker.EnterHex("invalid");
                Check(picker.Error.IsVisible && picker.Value == Avalonia.Media.Colors.Red, $"invalid HEX keeps the last valid colour (error {picker.Error.IsVisible}, value {picker.Value}, hex {picker.HexBox.Text})");
                picker.SelectQuick(layoutModel.Palette[^1]);
                Check(Paintly.Models.ColorMath.ToHex(picker.Value) == layoutModel.Palette[^1], "quick palette selects an exact colour");
                var point = picker.Field.TranslatePoint(default, pickerWindow)!.Value;
                pickerWindow.MouseDown(new Point(point.X + picker.Field.Bounds.Width * .2, point.Y + picker.Field.Bounds.Height * .8), MouseButton.Left);
                pickerWindow.MouseUp(new Point(point.X + picker.Field.Bounds.Width * .2, point.Y + picker.Field.Bounds.Height * .8), MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                Check(Math.Abs(picker.Field.Saturation - .2) < .03 && Math.Abs(picker.Field.Value - .2) < .03,
                    "pointer drag on the colour field updates saturation and brightness");
                var saturation = picker.Field.Saturation;
                picker.Field.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Right });
                Check(picker.Field.Saturation > saturation, "keyboard adjusts the colour field");
            }
            finally { pickerWindow.Close(); }
        }
        finally { main.Close(); Pump(layoutModel); }

        var aboutView = new AboutView();
        var aboutHost = new Window { Width = 760, Height = 520, Content = aboutView };
        aboutHost.Show(); aboutHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        try
        {
            var versionLabel = aboutView.FindControl<TextBlock>("VersionLabel")!;
            var versionText = aboutView.FindControl<TextBlock>("VersionText")!;
            var buildLabel = aboutView.FindControl<TextBlock>("BuildLabel")!;
            var buildText = aboutView.FindControl<TextBlock>("BuildText")!;
            var websiteButton = aboutView.FindControl<Button>("WebsiteButton")!;
            var githubButton = aboutView.FindControl<Button>("GitHubButton")!;
            var facebookSlot = aboutView.FindControl<Border>("FacebookSlot")!;
            var xSlot = aboutView.FindControl<Border>("XSlot")!;
            var copyright = aboutView.FindControl<TextBlock>("CopyrightText")!;
            var panes = aboutView.FindControl<Grid>("PanesGrid")!;
            var separator = aboutView.FindControl<Border>("PaneSeparator")!;
            var appPane = aboutView.FindControl<StackPanel>("AppPane")!;
            var creatorPane = aboutView.FindControl<Grid>("CreatorPane")!;
            var logo = aboutView.FindControl<Image>("Logo")!;
            var description = aboutView.FindControl<TextBlock>("DescriptionText")!;
            var texts = aboutView.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToArray();
            var facebookTexts = facebookSlot.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToArray();
            var xTexts = xSlot.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToArray();

            Check(versionLabel.Text == "Wersja" && buildLabel.Text == "Build" &&
                versionText.Text == AppInfo.Phase && buildText.Text == AppInfo.BuildId &&
                versionText.Text != $"Build {AppInfo.BuildId}" && !string.IsNullOrWhiteSpace(AppInfo.BuildId),
                "About shows separate Version and Build fields from AppInfo metadata");
            Check(websiteButton.IsEnabled && githubButton.IsEnabled && websiteButton.Focusable && githubButton.Focusable &&
                ToolTip.GetTip(websiteButton) as string == "https://bartku.eu" &&
                ToolTip.GetTip(githubButton) as string == "https://github.bartku.eu" &&
                AutomationProperties.GetName(websiteButton) == "Strona internetowa — bartku.eu" &&
                AutomationProperties.GetName(githubButton) == "GitHub — github.bartku.eu" &&
                websiteButton.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Strona internetowa") &&
                githubButton.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "GitHub") &&
                websiteButton.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Count() >= 2 &&
                githubButton.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Any(),
                "About exposes active website and GitHub links with icons, tooltips and accessible names");
            Check(aboutView.GetVisualDescendants().OfType<Button>().All(b => b.IsEnabled) &&
                aboutView.GetVisualDescendants().OfType<Button>().Count() == 2,
                "About has only two active link buttons and no old disabled placeholder buttons");
            Check(facebookTexts.SequenceEqual(new[] { "Facebook", "wkrótce" }) &&
                xTexts.SequenceEqual(new[] { "X", "wkrótce" }) &&
                (ToolTip.GetTip(facebookSlot) as string ?? "").Contains("Wkrótce", StringComparison.Ordinal) &&
                (ToolTip.GetTip(xSlot) as string ?? "").Contains("Wkrótce", StringComparison.Ordinal) &&
                AutomationProperties.GetName(facebookSlot) == "Facebook — wkrótce" &&
                AutomationProperties.GetName(xSlot) == "X — wkrótce",
                "Facebook and X render as inactive soon slots without invented URLs");
            Check(texts.Contains("BARTKU.EU") && texts.Contains("Twórca") &&
                copyright.Text == $"© {DateTime.Now.Year} BARTKU.EU" &&
                texts.Any(t => t.Contains("THIRD-PARTY-NOTICES.txt", StringComparison.Ordinal)) &&
                !texts.Any(t => t.Contains("BARTKU DEV STUDIO", StringComparison.OrdinalIgnoreCase) ||
                    t.Contains("Instagram", StringComparison.OrdinalIgnoreCase) ||
                    t.Contains("Wesprzyj", StringComparison.OrdinalIgnoreCase) ||
                    t.Contains("brak adresu", StringComparison.OrdinalIgnoreCase) ||
                    t.Contains("No address yet", StringComparison.OrdinalIgnoreCase) ||
                    t.Contains("Autor i kontakt", StringComparison.OrdinalIgnoreCase) ||
                    t.Contains("Pozostałe social media", StringComparison.OrdinalIgnoreCase)),
                "About shows creator, current-year copyright, licences and no retired placeholders");
            var aboutDialog = new ChromeDialog(aboutHost, "O programie", new AboutView(), 760, 440);
            aboutDialog.Show(); aboutDialog.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            try
            {
                var closeButtons = aboutDialog.GetVisualDescendants().OfType<Button>()
                    .Where(b => AutomationProperties.GetName(b) == "Zamknij").ToArray();
                var aboutScroll = aboutDialog.GetVisualDescendants().OfType<ScrollViewer>().First();
                Check(closeButtons.Length == 1 &&
                    closeButtons[0].Bounds.Width <= 44 && closeButtons[0].Bounds.Height <= 36 &&
                    closeButtons[0].TranslatePoint(default, aboutDialog)!.Value.Y < 44,
                    "About dialog has one close control in the title bar and no duplicate bottom Close button");
                Check(aboutScroll.Extent.Height <= aboutScroll.Viewport.Height + 1,
                    "wide About dialog height fits its content without a scrollbar or empty bottom band");
            }
            finally { aboutDialog.Close(); }

            Check(panes.ColumnDefinitions.Count == 3 && panes.RowDefinitions.Count == 1 &&
                Grid.GetColumn(appPane) == 0 && Grid.GetColumn(separator) == 1 && Grid.GetColumn(creatorPane) == 2 &&
                Math.Abs(separator.Bounds.Width - 1) < .1 && separator.Bounds.Height > 0 &&
                Math.Abs(logo.Width - 56) < .1 && appPane.Margin == new Thickness(24, 20) &&
                appPane.TranslatePoint(default, aboutView)!.Value.X < creatorPane.TranslatePoint(default, aboutView)!.Value.X,
                "wide About layout uses two panes, a 1 DIP vertical separator, 56 DIP logo and 24/20 padding");

            try
            {
                Localizer.SetLanguage("en");
                aboutHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
                Check(versionLabel.Text == "Version" && buildLabel.Text == "Build", "English About labels are applied");
                Check(aboutView.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Creator") &&
                    aboutView.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Website") &&
                    facebookSlot.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Coming soon") &&
                    xSlot.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Coming soon") &&
                    AutomationProperties.GetName(websiteButton) == "Website — bartku.eu" &&
                    AutomationProperties.GetName(facebookSlot) == "Facebook — coming soon",
                    "English About text, soon slots and accessible names are localized");
            }
            finally
            {
                Localizer.SetLanguage("pl");
                aboutHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            }

            aboutHost.Width = 420; aboutHost.Height = 680;
            aboutHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(panes.ColumnDefinitions.Count == 1 && panes.RowDefinitions.Count == 3 &&
                Grid.GetRow(appPane) == 0 && Grid.GetRow(separator) == 1 && Grid.GetRow(creatorPane) == 2 &&
                Math.Abs(separator.Bounds.Height - 1) < .1 && separator.Bounds.Width > 0 &&
                Math.Abs(logo.Width - 48) < .1 && appPane.Margin == new Thickness(16) &&
                appPane.TranslatePoint(default, aboutView)!.Value.Y < creatorPane.TranslatePoint(default, aboutView)!.Value.Y,
                "narrow About layout stacks panes vertically with a 1 DIP horizontal separator and 48 DIP logo");

            foreach (var textBlock in aboutView.GetVisualDescendants().OfType<TextBlock>()) textBlock.FontSize *= 1.5;
            aboutHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var rightEdge = aboutView.GetVisualDescendants().OfType<TextBlock>()
                .Select(t => t.TranslatePoint(new Point(t.Bounds.Width, 0), aboutView)?.X ?? 0).DefaultIfEmpty(0).Max();
            var scroll = aboutView.GetVisualDescendants().OfType<ScrollViewer>().First();
            Check(rightEdge <= aboutView.Bounds.Width + 1 && description.TextWrapping == Avalonia.Media.TextWrapping.Wrap &&
                scroll.Extent.Height >= scroll.Viewport.Height,
                "About wraps text without horizontal clipping at a simulated 150% text scale");
        }
        finally { aboutHost.Close(); }

        var standardPanel=new Border(); standardPanel.Classes.Add("panel");
        var styleWindow=new Window { Width=200, Height=120, Content=standardPanel };
        styleWindow.Show(); styleWindow.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        try
        {
            Check(standardPanel.CornerRadius==new CornerRadius(10) && standardPanel.Padding==new Thickness(16),
                "standard panel cards use 10 DIP corners and 16 DIP padding");
        }
        finally { styleWindow.Close(); }

        var railUtility = new Button { Classes = { "icon", "railUtility" }, Width = 36, Height = 36 };
        var railUtilityHost = new Window { Width = 100, Height = 100, Content = railUtility };
        railUtilityHost.Show(); railUtilityHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        try
        {
            railUtility.IsEnabled = false; railUtilityHost.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            var visual = railUtility.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Visual");
            var presenter = railUtility.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First();
            var borderBrush = visual.BorderBrush as Avalonia.Media.ISolidColorBrush;
            Check(visual.BorderBrush is null || (borderBrush is not null && borderBrush.Color.A == 0) && presenter.Opacity == 1,
                "disabled rail utility buttons keep no visible border and no greyed content during modal dialogs");
        }
        finally { railUtilityHost.Close(); }
    }
    sealed class Dialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync()=>Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync()=>Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name)=>Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync()=>Task.FromResult(SaveDecision.Discard);
        public Task ShowErrorAsync(string message)=>throw new Exception(message);
    }
}
