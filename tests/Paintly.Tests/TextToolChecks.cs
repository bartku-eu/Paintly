using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Paintly.Drawing;
using Paintly.Services;
using Paintly.ViewModels;
using Paintly.Views;
using SkiaSharp;

static class TextToolChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    static void PumpJobs() => Dispatcher.UIThread.RunJobs();
    static void Pump(MainViewModel vm)
    {
        var end = DateTime.UtcNow.AddSeconds(6);
        do { Dispatcher.UIThread.RunJobs(); if (!vm.IsBusy) return; Thread.Sleep(2); } while (DateTime.UtcNow < end);
        throw new Exception("Background document command did not finish");
    }
    static void Click(Window window, Point point)
    {
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        PumpJobs();
    }
    static void Drag(Window window, Point from, Point to)
    {
        window.MouseMove(from);
        window.MouseDown(from, MouseButton.Left);
        window.MouseMove(to);
        window.MouseUp(to, MouseButton.Left);
        PumpJobs();
    }
    static void PressKey(Interactive target, Key key)
    {
        target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });
        target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = key });
        PumpJobs();
    }
    sealed class Dialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name) => Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(SaveDecision.Discard);
        public Task ShowErrorAsync(string message) => throw new Exception(message);
    }

    public static void RunUi()
    {
        using var vm = new MainViewModel(new Dialogs());
        var window = new MainWindow { DataContext = vm, Width = 1240, Height = 820 };
        window.Show(); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
        try
        {
            var overlay = window.GetVisualDescendants().OfType<TextOverlayLayer>().Single();
            vm.Zoom = 50; window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(Math.Abs(overlay.Bounds.Width - 960) < .5 && Math.Abs(overlay.Bounds.Height - 640) < .5, "text overlay covers the document exactly");
            vm.Engine.Begin(new SKPoint(10, 10), 36, SKColors.Red, 255); vm.Engine.Commit();
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Tekst"); window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
            Check(overlay.IsHitTestVisible && overlay.Background is not null, "text tool activates the on-canvas overlay");

            Point Local(double docX, double docY) => new(docX * vm.Zoom / 100, docY * vm.Zoom / 100);
            Point Win(double docX, double docY) => overlay.TranslatePoint(Local(docX, docY), window)!.Value;

            Click(window, Win(120, 120));
            Check(overlay.ActiveTextId is not null && overlay.IsEditing && vm.Engine.TextCount == 1,
                "clicking with the text tool creates a field and enters edit mode immediately");
            var id = overlay.ActiveTextId!.Value;
            Check(overlay.Editor.IsVisible && overlay.Editor.IsFocused, "native text editor receives focus immediately");
            window.KeyTextInput("Witaj świecie"); PumpJobs();
            Check(vm.Engine.GetText(id)!.Text == "Witaj świecie" && overlay.Editor.Text == "Witaj świecie",
                "typing on the canvas edits the text box live (including Polish characters)");

            vm.FontSize = 48; vm.Bold = true; vm.SelectedColor = Brush.Parse("#DC2626"); PumpJobs();
            var styled = vm.Engine.GetText(id)!;
            Check(styled.FontSize == 48 && styled.Bold && styled.Color == new SKColor(0xDC, 0x26, 0x26),
                "font and colour controls update the active field live");
            Check(overlay.Editor.CaretBrush is ISolidColorBrush caretBrush && caretBrush.Color == Color.FromRgb(0xDC, 0x26, 0x26),
                "typing caret matches the text colour instead of the theme's white caret");
            var bounds = TextBoxLayout.Bounds(styled);
            bool insideInk = false;
            using (var composite = vm.Engine.CompositeSnapshot())
                for (int y = (int)bounds.Top; y < (int)bounds.Bottom && !insideInk; y++)
                    for (int x = (int)bounds.Left; x < (int)bounds.Right && !insideInk; x++)
                        insideInk = composite.GetPixel(x, y) != SKColors.White;
            Check(insideInk, "editable text is composited on screen and in exports");
            using (var raw = vm.Engine.Snapshot()) Check(raw.GetPixel((int)bounds.Left + 4, (int)bounds.Top + 8) == SKColors.White,
                "editable text does not alter the raster bitmap directly");

            double editorWidth = overlay.Editor.Width;
            vm.Zoom = 100; window.UpdateLayout(); PumpJobs();
            Check(overlay.IsEditing && Math.Abs(overlay.Editor.Width - editorWidth * 2) < 2,
                "active text editor scales with canvas zoom");
            vm.Zoom = 50; window.UpdateLayout(); PumpJobs();

            long beforeResizeRevision = vm.Engine.Revision;
            var br = new Point(bounds.Right * vm.Zoom / 100, bounds.Bottom * vm.Zoom / 100);
            var brWindow = overlay.TranslatePoint(br, window)!.Value;
            Drag(window, brWindow, new Point(brWindow.X - 60, brWindow.Y + 25));
            var resized = vm.Engine.GetText(id)!;
            Check(resized.Width < bounds.Width - 80 && vm.Engine.Revision > beforeResizeRevision,
                "dragging the corner handle resizes the text box");
            Check(TextBoxLayout.Lines(resized).Count >= 2 && overlay.IsEditing && overlay.Editor.IsVisible && overlay.Editor.IsFocused,
                "resize wraps the text and keeps typing active in text mode");
            Check(overlay.Editor.Width > 8 && Math.Abs(overlay.Editor.Width - (TextBoxLayout.Bounds(resized).Width - 12) * .5) < 1.5,
                "editor geometry follows the resized field");

            Click(window, Win(650, 520));
            Check(vm.Engine.GetText(id)!.Text == "Witaj świecie" && vm.Engine.TextCount == 2,
                "clicking outside commits the current field and starts a new one");
            var emptyId = overlay.ActiveTextId!.Value;
            Check(emptyId != id && overlay.IsEditing, "new field is active immediately");
            Click(window, Win(380, 480));
            Check(vm.Engine.GetText(emptyId) is null && vm.Engine.TextCount == 2,
                "whitespace-only field is discarded when clicking away");
            Check(overlay.ActiveTextId is not null && overlay.ActiveTextId != emptyId, "next click creates the next field");
            var temporaryId = overlay.ActiveTextId!.Value;

            Check(MainWindow.HandleShortcut(vm, new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.V }) && vm.SelectedTool.Name == "Kursor",
                "V selects the new cursor tool");
            PumpJobs(); window.UpdateLayout(); PumpJobs();
            Check(vm.Engine.GetText(temporaryId) is null && vm.Engine.TextCount == 1, "switching tools commits and drops an empty field");
            Check(overlay.ActiveTextId is null && !overlay.IsEditing && overlay.IsHitTestVisible, "cursor tool keeps the overlay active for selecting text");
            Check(!vm.ShowsTextStyle && vm.ToolHelp.Contains("pole tekstowe"),
                "cursor tool hides text style controls until a text box is selected and shows its hint");

            var existing = vm.Engine.GetText(id)!;
            var eb = TextBoxLayout.Bounds(existing);
            var inside = new SKPoint((eb.Left + eb.Right) / 2, (eb.Top + eb.Bottom) / 2);
            Click(window, Win(inside.X, inside.Y));
            Check(overlay.ActiveTextId == id && overlay.IsEditing && overlay.Editor.IsVisible && overlay.Editor.IsFocused && vm.ShowsTextStyle && vm.ShowsOpacity && !vm.ShowsSize,
                "cursor click selects the field, enters text editing and reveals text style controls");
            Check(overlay.Editor.Text == existing.Text, "editor shows the stored text when editing resumes");
            overlay.Editor.CaretIndex = overlay.Editor.Text?.Length ?? 0; PumpJobs();
            window.KeyTextInput("!"); PumpJobs();
            Check(vm.Engine.GetText(id)!.Text.EndsWith("!"), "typing in cursor mode edits the existing field");
            long beforeEscape = vm.Engine.Revision;
            PressKey(overlay.Editor, Key.Escape);
            Check(!overlay.IsEditing && !overlay.Editor.IsVisible && overlay.ActiveTextId == id,
                "Escape ends editing but keeps the field selected in cursor mode");
            Check(vm.Engine.Revision > beforeEscape && vm.Engine.GetText(id)!.Text.EndsWith("!"), "Escape commits the typing session to history");
            using (var nwResize = new Cursor(StandardCursorType.TopLeftCorner))
            using (var neResize = new Cursor(StandardCursorType.TopRightCorner))
            using (var moveAll = new Cursor(StandardCursorType.SizeAll))
            {
                var escBounds = TextBoxLayout.Bounds(vm.Engine.GetText(id)!);
                Point FieldPoint(double x, double y) => overlay.TranslatePoint(Local(x, y), window)!.Value;
                window.MouseMove(FieldPoint(escBounds.Left, escBounds.Top)); PumpJobs();
                Check(overlay.Cursor?.ToString() == nwResize.ToString(), "top-left corner shows the diagonal resize cursor");
                window.MouseMove(FieldPoint(escBounds.Right, escBounds.Top)); PumpJobs();
                Check(overlay.Cursor?.ToString() == neResize.ToString(), "top-right corner shows the opposite diagonal resize cursor");
                window.MouseMove(FieldPoint(escBounds.Left, (escBounds.Top + escBounds.Bottom) / 2)); PumpJobs();
                Check(overlay.Cursor?.ToString() == moveAll.ToString(), "frame edge shows the four-way move cursor");
                window.MouseMove(Win(680, 520)); PumpJobs();
            }

            long beforeStyle = vm.Engine.Revision;
            vm.Italic = true; PumpJobs();
            Check(vm.Engine.GetText(id)!.Italic && vm.Engine.Revision > beforeStyle, "style change on a selected (non-editing) field is a history step");

            PressKey(overlay, Key.Delete);
            Check(vm.Engine.TextCount == 0 && overlay.ActiveTextId is null, "Delete removes the selected text field instead of pixels");
            Check(vm.Engine.Sample(10, 10).Red > 200, "deleting a text field leaves raster pixels untouched");
            vm.UndoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.TextCount == 1 && vm.Engine.GetText(id) is { Italic: true },
                "Undo restores the deleted field with the style it had when deleted");
            vm.RedoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.TextCount == 0, "Redo deletes the restored field again");
            vm.UndoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.TextCount == 1 && overlay.ActiveTextId is null, "undo works even after the field was deselected");
            vm.UndoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.TextCount == 1 && vm.Engine.GetText(id) is { Italic: false },
                "style change is a separate undo step from the text content");
            vm.RedoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.GetText(id) is { Italic: true }, "redo re-applies the style change");

            existing = vm.Engine.GetText(id)!; eb = TextBoxLayout.Bounds(existing);
            inside = new SKPoint((eb.Left + eb.Right) / 2, (eb.Top + eb.Bottom) / 2);
            Click(window, Win(650, 500));
            Check(overlay.ActiveTextId is null && !overlay.IsEditing && !vm.ShowsTextStyle, "cursor click outside any field deselects it and hides text style controls");
            Click(window, Win(inside.X, inside.Y));
            Check(overlay.IsEditing && overlay.ActiveTextId == id, "cursor can reselect a committed field");
            overlay.Editor.CaretIndex = overlay.Editor.Text?.Length ?? 0; PumpJobs();
            window.KeyTextInput("?"); PumpJobs();
            long beforeOutside = vm.Engine.Revision;
            Click(window, Win(680, 520));
            Check(overlay.ActiveTextId is null && !overlay.IsEditing && vm.Engine.Revision > beforeOutside && vm.Engine.GetText(id)!.Text.EndsWith("?"),
                "clicking outside commits and closes the edited field in cursor mode");

            var beforeMove = vm.Engine.GetText(id)!;
            var mb = TextBoxLayout.Bounds(beforeMove);
            var edge = Local(mb.Left, (mb.Top + mb.Bottom) / 2);
            var edgeWindow = overlay.TranslatePoint(edge, window)!.Value;
            var movedLocal = Local(mb.Left + 60, (mb.Top + mb.Bottom) / 2 + 35);
            Drag(window, edgeWindow, overlay.TranslatePoint(movedLocal, window)!.Value);
            var moved = vm.Engine.GetText(id)!;
            Check(Math.Abs(moved.X - (beforeMove.X + 60)) < 2 && Math.Abs(moved.Y - (beforeMove.Y + 35)) < 2,
                "dragging the frame moves the text box in cursor mode");
            Check(overlay.ActiveTextId == id && !overlay.IsEditing, "moving selects the field without entering text editing");
            vm.UndoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(Math.Abs(vm.Engine.GetText(id)!.X - beforeMove.X) < .1 && Math.Abs(vm.Engine.GetText(id)!.Y - beforeMove.Y) < .1,
                "undo restores the moved field position");
            Check(vm.Engine.Sample(10, 10).Red > 200, "text operations never disturb unrelated raster pixels");

            // Undo inside the native editor remains local, while toolbar Undo after commit reverts the whole text session.
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Tekst"); window.UpdateLayout(); PumpJobs();
            Click(window, Win(300, 300));
            var second = overlay.ActiveTextId!.Value;
            window.KeyTextInput("ABC"); PumpJobs();
            Check(vm.Engine.GetText(second)!.Text == "ABC", "second field is created and typed");
            long nativeRev = vm.Engine.Revision;
            window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, null); Pump(vm); PumpJobs();
            Check(overlay.IsEditing && overlay.Editor.Text == "" && vm.Engine.GetText(second)?.Text == "" && vm.Engine.Revision == nativeRev,
                "Ctrl+Z in the active editor undoes typing natively without touching document history");
            window.KeyPress(Key.Y, RawInputModifiers.Control, PhysicalKey.Y, null); Pump(vm); PumpJobs();
            Check(overlay.IsEditing && overlay.Editor.Text == "ABC" && vm.Engine.GetText(second)?.Text == "ABC",
                "Ctrl+Y redoes native text editing inside the field");
            vm.SelectedTool = vm.Tools.First(t => t.Name == "Pisak"); window.UpdateLayout(); PumpJobs();
            Check(vm.Engine.GetText(second)!.Text == "ABC" && overlay.ActiveTextId is null && !overlay.IsHitTestVisible,
                "leaving the text tool commits the text and releases the overlay");
            vm.UndoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.GetText(second) is null && vm.Engine.GetText(id) is not null, "one Undo removes the whole committed text insertion");
            vm.RedoCommand.Execute(null); Pump(vm); PumpJobs();
            Check(vm.Engine.GetText(second)?.Text == "ABC", "Redo restores the committed text insertion");

            // A single finger with the text tool places a field instead of panning; two fingers still navigate.
            using var touchVm = new MainViewModel(new Dialogs());
            var touchWindow = new MainWindow { DataContext = touchVm, Width = 1240, Height = 820 };
            touchWindow.Show(); touchWindow.UpdateLayout(); PumpJobs();
            try
            {
                touchVm.SelectedTool = touchVm.Tools.First(t => t.Name == "Tekst"); touchWindow.UpdateLayout(); PumpJobs();
                var touchOverlay = touchWindow.GetVisualDescendants().OfType<TextOverlayLayer>().Single();
                var touchViewport = touchWindow.FindControl<CanvasViewport>("Viewport")!;
                var point = touchOverlay.TranslatePoint(new Point(80, 80), touchWindow)!.Value;
                var offsetBefore = touchViewport.Offset;
                using (var finger = touchWindow.TouchBegin(point))
                {
                    touchWindow.TouchMove(finger, new Point(point.X + 18, point.Y + 12));
                    touchWindow.TouchEnd(finger, new Point(point.X + 18, point.Y + 12));
                }
                PumpJobs();
                Check(touchOverlay.ActiveTextId is not null && touchOverlay.IsEditing && touchVm.Engine.TextCount == 1 && touchViewport.Offset == offsetBefore,
                    "single-finger tap with the text tool creates a field instead of panning");
                Check(touchOverlay.Editor.IsFocused, "finger tap focuses the text editor for the on-screen keyboard");
                touchWindow.KeyTextInput("Dotyk"); PumpJobs();
                Check(touchVm.Engine.GetText(touchOverlay.ActiveTextId!.Value)?.Text == "Dotyk", "text typed after a finger tap edits the field");
                using (var first = touchWindow.TouchBegin(point)) using (var secondFinger = touchWindow.TouchBegin(new Point(point.X + 140, point.Y)))
                {
                    Check(!touchOverlay.IsEditing && touchOverlay.ActiveTextId is null, "second finger commits text editing before navigation");
                    touchWindow.TouchMove(secondFinger, new Point(point.X + 180, point.Y));
                    touchWindow.TouchEnd(secondFinger, new Point(point.X + 180, point.Y));
                    touchWindow.TouchEnd(first, new Point(point.X, point.Y));
                }
                PumpJobs();
                Check(touchVm.Engine.GetText(touchOverlay.ActiveTextId ?? Guid.Empty) is null && touchVm.Engine.TextCount == 1,
                    "pinch navigation after text editing keeps the committed text cleanly");
            }
            finally { touchWindow.Close(); PumpJobs(); }
        }
        finally { window.Close(); PumpJobs(); }
    }
}
