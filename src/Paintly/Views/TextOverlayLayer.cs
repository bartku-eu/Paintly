using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Paintly.Drawing;
using Paintly.Services;
using Paintly.ViewModels;
using SkiaSharp;

namespace Paintly.Views;

/// <summary>
/// On-canvas text editing layer. It sits exactly over the document, hosts a native TextBox for the active
/// field (caret, selection, touch keyboard) and draws temporary frames and resize handles as an overlay.
/// </summary>
public sealed class TextOverlayLayer : Canvas
{
    private enum Corner { None, TopLeft, TopRight, BottomLeft, BottomRight }
    private enum DragMode { None, Move, Resize }
    private sealed class DecorationLayer(TextOverlayLayer owner) : Control
    {
        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); IsHitTestVisible = false; }
        public override void Render(DrawingContext context) => owner.DrawDecorations(context);
    }

    private static readonly Cursor ArrowCursor = new(StandardCursorType.Arrow);
    private static readonly Cursor IBeamCursor = new(StandardCursorType.Ibeam);
    private static readonly Cursor MoveCursor = new(StandardCursorType.SizeAll);
    private static readonly Cursor NorthWestResizeCursor = new(StandardCursorType.TopLeftCorner);
    private static readonly Cursor NorthEastResizeCursor = new(StandardCursorType.TopRightCorner);

    private static Cursor CornerCursor(Corner corner) => corner switch
    {
        Corner.TopLeft or Corner.BottomRight => NorthWestResizeCursor,
        Corner.TopRight or Corner.BottomLeft => NorthEastResizeCursor,
        _ => MoveCursor,
    };

    private readonly TextBox editor;
    private readonly DecorationLayer decoration;
    private MainViewModel? vm;
    private RasterDocument? engine;
    private Guid? activeId;
    private bool editing;
    private bool syncingEditor, suppressStyle;
    private Guid? hoverId;
    private TextObject[] sessionBaseline = Array.Empty<TextObject>();
    private long sessionRevision;
    private DragMode dragMode;
    private Corner dragCorner;
    private SKPoint dragStartDoc;
    private Rect dragStartRect;
    private TextObject? dragStartObject;
    private IPointer? dragPointer;

    public TextOverlayLayer()
    {
        ClipToBounds = false;
        Focusable = true;
        IsHitTestVisible = false;
        Background = null;
        editor = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Background = Avalonia.Media.Brushes.Transparent,
            BorderThickness = new Thickness(0),
            BorderBrush = Avalonia.Media.Brushes.Transparent,
            Padding = new Thickness(0),
            MinWidth = 0,
            MinHeight = 0,
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Top,
            TextAlignment = TextAlignment.Left,
            IsVisible = false,
            Cursor = IBeamCursor,
            PlaceholderText = Localizer.T("Wpisz tekst…"),
        };
        foreach (var key in new[] { "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused", "TextControlBackgroundDisabled" })
            editor.Resources[key] = Avalonia.Media.Brushes.Transparent;
        foreach (var key in new[] { "TextControlBorderBrush", "TextControlBorderBrushPointerOver", "TextControlBorderBrushFocused", "TextControlBorderBrushDisabled" })
            editor.Resources[key] = Avalonia.Media.Brushes.Transparent;
        editor.Resources["TextControlBorderThemeThickness"] = new Thickness(0);
        editor.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
        editor.Resources["TextControlThemePadding"] = new Thickness(0);
        editor.Resources["TextControlThemeMinHeight"] = 0d;
        editor.Resources["TextControlThemeMinWidth"] = 0d;
        AutomationProperties.SetName(editor, Localizer.T("Pole tekstowe"));
        editor.TextChanged += EditorTextChanged;
        AddHandler(KeyDownEvent, PreviewKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        decoration = new DecorationLayer(this) { IsHitTestVisible = false, Focusable = false };
        Children.Add(editor);
        Children.Add(decoration);
        DataContextChanged += (_, _) => Bind();
        AttachedToVisualTree += (_, _) => Bind();
        DetachedFromVisualTree += (_, _) => Unbind();
        SizeChanged += (_, _) => UpdateEditorAndDecorations();
    }

    public Guid? ActiveTextId => activeId;
    public bool IsEditing => editing;
    public bool HasActiveText => editing || activeId is not null;
    public TextBox Editor => editor;

    private void Bind()
    {
        var next = DataContext as MainViewModel;
        if (ReferenceEquals(next, vm)) return;
        Unbind();
        vm = next;
        if (vm is null) return;
        engine = vm.Engine;
        vm.PropertyChanged += ViewModelChanged;
        vm.VisualChanged += VisualChanged;
        vm.CancelInteraction += CommitAndDeselect;
        editor.PlaceholderText = Localizer.T("Wpisz tekst…");
        RefreshMode();
        UpdateEditorAndDecorations();
    }

    private void Unbind()
    {
        if (vm is not null)
        {
            vm.PropertyChanged -= ViewModelChanged;
            vm.VisualChanged -= VisualChanged;
            vm.CancelInteraction -= CommitAndDeselect;
        }
        if (vm is not null && vm.EditingTextId is not null) vm.EditingTextId = null;
        vm?.SetActiveTextBox(false);
        vm = null; engine = null; activeId = null; editing = false; hoverId = null;
        dragMode = DragMode.None; dragPointer = null;
        if (editor is not null) editor.IsVisible = false;
    }

    private double ScaleX => engine is { Width: > 0 } && Bounds.Width > 0 ? Bounds.Width / engine.Width : 1;
    private double ScaleY => engine is { Height: > 0 } && Bounds.Height > 0 ? Bounds.Height / engine.Height : 1;
    private bool TextMode => vm is not null && vm.SelectedTool.Name is "Tekst" or "Kursor";
    private bool CursorTool => vm?.SelectedTool.Name == "Kursor";

    private SKPoint ToDocument(Point point)
    {
        if (engine is null || Bounds.Width <= 0 || Bounds.Height <= 0) return default;
        return new SKPoint((float)(point.X / Bounds.Width * engine.Width), (float)(point.Y / Bounds.Height * engine.Height));
    }
    private Point ToScreen(SKPoint point) => new(point.X * ScaleX, point.Y * ScaleY);
    private Rect ScreenRect(TextObject text)
    {
        var b = TextBoxLayout.Bounds(text);
        return new Rect(b.Left * ScaleX, b.Top * ScaleY, b.Width * ScaleX, b.Height * ScaleY);
    }
    private static Rect Expand(Rect rect, double amount) => new(rect.X - amount, rect.Y - amount, Math.Max(0, rect.Width + 2 * amount), Math.Max(0, rect.Height + 2 * amount));

    private void RefreshMode()
    {
        bool textMode = TextMode;
        if (!textMode && (activeId is not null || editing)) CommitAndDeselect();
        IsHitTestVisible = textMode;
        Background = textMode ? Avalonia.Media.Brushes.Transparent : null;
        if (!textMode)
        {
            hoverId = null;
            editor.IsVisible = false;
            dragMode = DragMode.None;
            vm?.SetActiveTextBox(false);
        }
        else
        {
            Cursor = CursorTool ? ArrowCursor : IBeamCursor;
            vm?.SetActiveTextBox(activeId is not null);
            UpdateEditorVisibility();
        }
        decoration.InvalidateVisual();
    }

    private void UpdateOverlayMode() => RefreshMode();

    private void ViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (vm is null) return;
        if (e.PropertyName == nameof(MainViewModel.SelectedTool))
        {
            hoverId = null;
            RefreshMode();
            UpdateEditorAndDecorations();
            return;
        }
        if (e.PropertyName == nameof(MainViewModel.Engine) || e.PropertyName == "Document")
        {
            VisualChanged();
            return;
        }
        if (e.PropertyName is nameof(MainViewModel.Zoom) or nameof(MainViewModel.CanvasWidth) or nameof(MainViewModel.CanvasHeight))
        {
            UpdateEditorAndDecorations();
            return;
        }
        if (e.PropertyName is nameof(MainViewModel.FontSize) or nameof(MainViewModel.FontFamily) or nameof(MainViewModel.Bold)
            or nameof(MainViewModel.Italic) or nameof(MainViewModel.Opacity) or nameof(MainViewModel.SelectedColor) or nameof(MainViewModel.SpecialColor))
        {
            if (!suppressStyle) ApplyStyleToActive();
        }
    }

    private void VisualChanged()
    {
        if (vm is null) return;
        if (!ReferenceEquals(engine, vm.Engine))
        {
            CloseEditor();
            engine = vm.Engine; activeId = null; editing = false; hoverId = null;
            dragMode = DragMode.None; dragPointer = null;
            if (engine is not null) { sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision; }
            RefreshMode();
        }
        else if (engine is not null && activeId is { } id)
        {
            var text = engine.GetText(id);
            if (text is null)
            {
                CloseEditor(); activeId = null; editing = false; dragMode = DragMode.None; dragPointer = null;
                vm?.SetActiveTextBox(false);
            }
            else if (!editing && dragMode == DragMode.None)
            {
                sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision;
                UpdateEditorVisibility();
            }
            else if (editing) UpdateEditorBounds(text);
        }
        decoration.InvalidateVisual();
    }

    private void CloseEditor()
    {
        editor.IsVisible = false;
        if (vm is not null && vm.EditingTextId is not null) vm.EditingTextId = null;
        dragMode = DragMode.None;
        if (dragPointer is not null) { dragPointer.Capture(null); dragPointer = null; }
    }

    private void EditorTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (syncingEditor || vm is null || engine is null || activeId is not { } id || !editing) return;
        string value = editor.Text ?? "";
        if (!engine.UpdateTextLive(id, t => t.Text = value)) return;
        var text = engine.GetText(id);
        if (text is not null) UpdateEditorBounds(text);
        decoration.InvalidateVisual();
        vm.NotifyTextChanged(false);
    }

    private void PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (vm is null) return;
        if (editing)
        {
            // Keep text-editing shortcuts inside the native editor instead of triggering canvas commands.
            if (e.KeyModifiers == KeyModifiers.Control)
            {
                switch (e.Key)
                {
                    case Key.Z: e.Handled = true; if (editor.CanUndo) editor.Undo(); return;
                    case Key.Y: e.Handled = true; if (editor.CanRedo) editor.Redo(); return;
                    case Key.A: e.Handled = true; editor.SelectAll(); return;
                    case Key.C: e.Handled = true; if (editor.CanCopy) editor.Copy(); return;
                    case Key.X: e.Handled = true; if (editor.CanCut) editor.Cut(); return;
                    case Key.V: e.Handled = true; if (editor.CanPaste) editor.Paste(); return;
                }
            }
            if (e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift) && e.Key == Key.Z)
            {
                e.Handled = true; if (editor.CanRedo) editor.Redo(); return;
            }
        }
        if (e.Key != Key.Escape) return;
        if (!editing && activeId is null) return;
        e.Handled = true;
        HandleEscape();
    }

    private void HandleEscape()
    {
        if (vm is null || engine is null) return;
        if (editing)
        {
            CommitActive(removeIfEmpty: true);
            editing = false;
            editor.IsVisible = false;
            if (vm.EditingTextId is not null) vm.EditingTextId = null;
            decoration.InvalidateVisual();
            if (CursorTool)
            {
                if (activeId is { } id && engine.GetText(id) is not null) { sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision; Focus(); }
                else { activeId = null; vm?.SetActiveTextBox(false); }
            }
            else CommitAndDeselect();
            UpdateEditorAndDecorations();
        }
        else CommitAndDeselect();
    }

    public void CommitAndDeselect()
    {
        CommitActive(removeIfEmpty: true);
        activeId = null; editing = false; hoverId = null;
        vm?.SetActiveTextBox(false);
        CloseEditor();
        sessionBaseline = Array.Empty<TextObject>(); sessionRevision = 0;
        decoration.InvalidateVisual();
    }

    private bool CommitActive(bool removeIfEmpty)
    {
        if (vm is null || engine is null || activeId is not { } id) return false;
        var current = engine.GetText(id);
        if (current is not null && removeIfEmpty && string.IsNullOrWhiteSpace(current.Text))
            engine.RemoveTextLive(id);
        bool changed = engine.CommitTextChange(sessionBaseline, sessionRevision);
        if (changed) vm.NotifyTextChanged(true);
        sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision;
        decoration.InvalidateVisual();
        return changed;
    }

    private void ApplyStyleToActive()
    {
        if (vm is null || engine is null || activeId is not { } id || !TextMode) return;
        var current = engine.GetText(id);
        if (current is null) return;
        var color = vm.ActiveColor;
        byte opacity = (byte)Math.Round(vm.Opacity * 255 / 100);
        engine.UpdateTextLive(id, t =>
        {
            t.FontFamily = vm.FontFamily; t.FontSize = (float)vm.FontSize;
            t.Bold = vm.Bold; t.Italic = vm.Italic;
            t.Color = color; t.Opacity = opacity;
        });
        var updated = engine.GetText(id);
        if (updated is not null)
        {
            if (editing)
            {
                UpdateEditorBounds(updated);
                decoration.InvalidateVisual();
                vm.NotifyTextChanged(false);
            }
            else
            {
                decoration.InvalidateVisual();
                if (!CommitActive(removeIfEmpty: false)) vm.NotifyTextChanged(false);
            }
        }
    }

    /// <summary>Makes the right-panel style controls reflect the active text box without echoing changes back.</summary>
    private void SyncStylePanel(TextObject text)
    {
        if (vm is null) return;
        suppressStyle = true;
        try
        {
            if (vm.FontFamily != text.FontFamily) vm.FontFamily = text.FontFamily;
            if (Math.Abs(vm.FontSize - text.FontSize) > .001) vm.FontSize = text.FontSize;
            if (vm.Bold != text.Bold) vm.Bold = text.Bold;
            if (vm.Italic != text.Italic) vm.Italic = text.Italic;
            double percent = Math.Clamp(text.Opacity * 100.0 / 255, 1, 100);
            if (Math.Abs(vm.Opacity - percent) > .6) vm.Opacity = percent;
            var color = Color.FromArgb(255, text.Color.Red, text.Color.Green, text.Color.Blue);
            if (vm.SelectedColor is not ISolidColorBrush brush || brush.Color != color) vm.SelectedColor = new SolidColorBrush(color);
            if (vm.SpecialColor.Length > 0) vm.SelectSpecial("");
        }
        finally { suppressStyle = false; }
    }

    private void UpdateEditorAndDecorations()
    {
        decoration.Width = Math.Max(0, Bounds.Width);
        decoration.Height = Math.Max(0, Bounds.Height);
        Canvas.SetLeft(decoration, 0); Canvas.SetTop(decoration, 0);
        UpdateEditorVisibility();
        decoration.InvalidateVisual();
    }

    private void UpdateEditorVisibility()
    {
        if (vm is null || engine is null || activeId is not { } id || !editing || !TextMode) { editor.IsVisible = false; return; }
        var text = engine.GetText(id);
        if (text is null) { editor.IsVisible = false; return; }
        UpdateEditorBounds(text);
    }

    private void UpdateEditorBounds(TextObject text)
    {
        if (vm is null || engine is null || !editing || !TextMode || Bounds.Width <= 0 || Bounds.Height <= 0) { if (!editing) editor.IsVisible = false; return; }
        editor.IsVisible = true;
        double sx = ScaleX, sy = ScaleY;
        var b = TextBoxLayout.Bounds(text);
        Canvas.SetLeft(editor, (b.Left + TextBoxLayout.Padding) * sx);
        Canvas.SetTop(editor, (b.Top + TextBoxLayout.Padding) * sy);
        editor.Width = Math.Max(8, (b.Width - 2 * TextBoxLayout.Padding) * sx);
        editor.Height = Math.Max(8, (b.Height - 2 * TextBoxLayout.Padding) * sy);
        ApplyEditorStyle(text, sy);
    }

    private void ApplyEditorStyle(TextObject text, double scale)
    {
        editor.FontFamily = new FontFamily(string.IsNullOrWhiteSpace(text.FontFamily) ? "Segoe UI" : text.FontFamily);
        editor.FontSize = Math.Max(4, text.FontSize * scale);
        editor.FontWeight = text.Bold ? FontWeight.Bold : FontWeight.Normal;
        editor.FontStyle = text.Italic ? FontStyle.Italic : FontStyle.Normal;
        editor.Foreground = new SolidColorBrush(Color.FromArgb(text.Opacity, text.Color.Red, text.Color.Green, text.Color.Blue));
        // Match the caret to the text colour so the dark theme's white caret does not hide letters on a light canvas.
        editor.CaretBrush = new SolidColorBrush(Color.FromRgb(text.Color.Red, text.Color.Green, text.Color.Blue));
    }

    private void LoadEditorText(TextObject text)
    {
        syncingEditor = true;
        try { if (editor.Text != text.Text) editor.Text = text.Text ?? ""; }
        finally { syncingEditor = false; }
    }

    private void BeginEditing(Guid id, int? caret = null, bool captureBaseline = true)
    {
        if (vm is null || engine is null || !TextMode) return;
        var text = engine.GetText(id);
        if (text is null) return;
        dragMode = DragMode.None;
        if (dragPointer is not null) { dragPointer.Capture(null); dragPointer = null; }
        if (captureBaseline) { sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision; }
        activeId = id; editing = true; hoverId = null;
        vm.SetActiveTextBox(true);
        vm.EditingTextId = id;
        SyncStylePanel(text);
        // Panel synchronisation may have modified nothing; reload current values after it.
        text = engine.GetText(id) ?? text;
        LoadEditorText(text);
        UpdateEditorBounds(text);
        editor.IsVisible = true;
        editor.Focus();
        int length = editor.Text?.Length ?? 0;
        editor.CaretIndex = Math.Clamp(caret ?? length, 0, length);
        // On touch the canvas can take focus after the press handler; focus again on the next input turn.
        Dispatcher.UIThread.Post(() => { if (editing && activeId == id && editor.IsVisible) editor.Focus(); }, DispatcherPriority.Background);
        decoration.InvalidateVisual();
        vm.NotifyTextChanged(false);
    }

    private void SelectOnly(Guid id)
    {
        if (vm is null || engine is null) return;
        var text = engine.GetText(id);
        if (text is null) { CommitAndDeselect(); return; }
        activeId = id; editing = false; editor.IsVisible = false;
        vm.SetActiveTextBox(true);
        if (vm.EditingTextId is not null) vm.EditingTextId = null;
        sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision;
        SyncStylePanel(text);
        Cursor = CursorTool ? ArrowCursor : IBeamCursor;
        Focus();
        decoration.InvalidateVisual();
        vm.NotifyTextChanged(false);
    }

    private TextObject? FindTextAt(SKPoint doc)
    {
        if (engine is null) return null;
        var items = engine.TextObjects;
        for (int i = items.Count - 1; i >= 0; i--)
            if (TextBoxLayout.Bounds(items[i]).Contains(doc.X, doc.Y)) return items[i];
        return null;
    }

    private Corner HitHandle(TextObject text, Point point)
    {
        const double radius = 9;
        var rect = ScreenRect(text);
        double Distance(Point a, Point b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        if (Distance(point, rect.TopLeft) <= radius) return Corner.TopLeft;
        if (Distance(point, rect.TopRight) <= radius) return Corner.TopRight;
        if (Distance(point, rect.BottomLeft) <= radius) return Corner.BottomLeft;
        if (Distance(point, rect.BottomRight) <= radius) return Corner.BottomRight;
        return Corner.None;
    }

    private static bool IsOnEdge(Rect rect, Point point)
    {
        double band = Math.Min(7, Math.Max(4, Math.Min(rect.Width, rect.Height) * .2));
        var outer = Expand(rect, 3);
        if (!outer.Contains(point)) return false;
        var inner = Expand(rect, -band);
        return inner.Width <= 0 || inner.Height <= 0 || !inner.Contains(point);
    }

    private static int CaretIndexFromPoint(TextObject text, SKPoint docPoint)
    {
        string value = text.Text ?? "";
        if (value.Length == 0) return 0;
        try
        {
            using var face = SKTypeface.FromFamilyName(text.FontFamily, text.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, text.Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
            using var font = new SKFont(face, text.FontSize);
            float lineHeight = MathF.Max(text.FontSize * 1.25f, font.Metrics.Descent - font.Metrics.Ascent);
            var paragraphs = value.Replace("\r", "").Split('\n');
            int paragraph = Math.Clamp((int)MathF.Floor((docPoint.Y - (text.Y + TextBoxLayout.Padding)) / MathF.Max(1, lineHeight)), 0, paragraphs.Length - 1);
            int start = 0; for (int i = 0; i < paragraph; i++) start += paragraphs[i].Length + 1;
            string line = paragraphs[paragraph];
            float x = docPoint.X - (text.X + TextBoxLayout.Padding);
            if (x <= 0) return start;
            int offset = 0;
            while (offset < line.Length && font.MeasureText(line[..(offset + 1)]) <= x) offset++;
            return Math.Clamp(start + offset, 0, value.Length);
        }
        catch { return value.Length; }
    }

    private void StartDrag(DragMode mode, Corner corner, Guid id, Point origin, IPointer pointer)
    {
        if (vm is null || engine is null) return;
        var text = engine.GetText(id);
        if (text is null) return;
        if (editing)
        {
            CommitActive(removeIfEmpty: false); editing = false; editor.IsVisible = false;
            if (vm.EditingTextId is not null) vm.EditingTextId = null;
        }
        activeId = id;
        vm.SetActiveTextBox(true);
        sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision;
        dragMode = mode; dragCorner = corner;
        dragStartDoc = ToDocument(origin);
        dragStartObject = text;
        var startBounds = TextBoxLayout.Bounds(text);
        dragStartRect = new Rect(startBounds.Left, startBounds.Top, startBounds.Width, startBounds.Height);
        dragPointer = pointer; pointer.Capture(this);
        Cursor = mode == DragMode.Move ? MoveCursor : CornerCursor(corner);
        decoration.InvalidateVisual();
    }

    private void ApplyDrag(SKPoint doc)
    {
        if (vm is null || engine is null || activeId is not { } id || dragMode == DragMode.None || dragStartObject is null) return;
        if (dragMode == DragMode.Move)
        {
            float dx = doc.X - dragStartDoc.X, dy = doc.Y - dragStartDoc.Y;
            engine.UpdateTextLive(id, t => { t.X = dragStartObject.X + dx; t.Y = dragStartObject.Y + dy; });
        }
        else
        {
            float fixedX = (float)(dragCorner is Corner.TopLeft or Corner.BottomLeft ? dragStartRect.Right : dragStartRect.Left);
            float fixedY = (float)(dragCorner is Corner.TopLeft or Corner.TopRight ? dragStartRect.Bottom : dragStartRect.Top);
            float left = (float)dragStartRect.Left, right = (float)dragStartRect.Right, top = (float)dragStartRect.Top, bottom = (float)dragStartRect.Bottom;
            if (dragCorner is Corner.TopRight or Corner.BottomRight) right = Math.Max(doc.X, fixedX + TextBoxLayout.MinWidth);
            if (dragCorner is Corner.TopLeft or Corner.BottomLeft) left = Math.Min(doc.X, fixedX - TextBoxLayout.MinWidth);
            if (dragCorner is Corner.BottomLeft or Corner.BottomRight) bottom = Math.Max(doc.Y, fixedY + TextBoxLayout.MinHeight);
            if (dragCorner is Corner.TopLeft or Corner.TopRight) top = Math.Min(doc.Y, fixedY - TextBoxLayout.MinHeight);
            float width = Math.Max(TextBoxLayout.MinWidth, right - left), height = Math.Max(TextBoxLayout.MinHeight, bottom - top);
            float x = dragCorner is Corner.TopLeft or Corner.BottomLeft ? fixedX - width : fixedX;
            float y = dragCorner is Corner.TopLeft or Corner.TopRight ? fixedY - height : fixedY;
            engine.UpdateTextLive(id, t => { t.X = x; t.Y = y; t.Width = width; t.Height = height; });
            var updated = engine.GetText(id);
            if (updated is not null)
            {
                var effective = TextBoxLayout.Bounds(updated);
                bool leftEdge = dragCorner is Corner.TopLeft or Corner.BottomLeft;
                bool topEdge = dragCorner is Corner.TopLeft or Corner.TopRight;
                if (leftEdge || topEdge)
                    engine.UpdateTextLive(id, t => { if (leftEdge) t.X = fixedX - effective.Width; if (topEdge) t.Y = fixedY - effective.Height; });
            }
        }
        UpdateEditorAndDecorations();
        vm.NotifyTextChanged(false);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (vm is null || engine is null || !TextMode || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        if (IsFromEditor(e.Source)) return;
        var properties = e.GetCurrentPoint(this).Properties;
        if (e.Pointer.Type == PointerType.Mouse && !properties.IsLeftButtonPressed) return;
        var point = e.GetPosition(this);
        var doc = ToDocument(point);
        string tool = vm.SelectedTool.Name;

        if (activeId is { } currentId && engine.GetText(currentId) is { } activeText)
        {
            var corner = HitHandle(activeText, point);
            if (corner != Corner.None) { StartDrag(DragMode.Resize, corner, currentId, point, e.Pointer); e.Handled = true; return; }
            if (IsOnEdge(ScreenRect(activeText), point)) { StartDrag(DragMode.Move, Corner.None, currentId, point, e.Pointer); e.Handled = true; return; }
        }

        if (tool == "Kursor")
        {
            var hit = FindTextAt(doc);
            if (hit is not null)
            {
                if (activeId == hit.Id)
                {
                    BeginEditing(hit.Id, CaretIndexFromPoint(hit, doc));
                    e.Handled = true; return;
                }
                if (editing)
                {
                    CommitActive(removeIfEmpty: true); editing = false; editor.IsVisible = false;
                    if (vm.EditingTextId is not null) vm.EditingTextId = null;
                }
                if (IsOnEdge(ScreenRect(hit), point))
                {
                    SelectOnly(hit.Id);
                    StartDrag(DragMode.Move, Corner.None, hit.Id, point, e.Pointer);
                }
                else BeginEditing(hit.Id, CaretIndexFromPoint(hit, doc));
                e.Handled = true; return;
            }
            CommitAndDeselect();
            e.Handled = true; return;
        }

        // Text tool: clicking away from the active field commits it and starts a new field at the click point.
        CommitAndDeselect();
        CreateField(doc);
        e.Handled = true;
    }

    private bool IsFromEditor(object? source)
    {
        if (source is not Visual visual) return false;
        return ReferenceEquals(visual, editor) || visual.GetVisualAncestors().Contains(editor);
    }

    private void CreateField(SKPoint doc)
    {
        if (vm is null || engine is null) return;
        var baseline = engine.CaptureTexts(); long revision = engine.Revision;
        var text = new TextObject
        {
            Text = "", X = doc.X, Y = doc.Y, Width = 260, Height = 46,
            FontFamily = vm.FontFamily, FontSize = (float)vm.FontSize, Bold = vm.Bold, Italic = vm.Italic,
            Color = vm.ActiveColor, Opacity = (byte)Math.Round(vm.Opacity * 255 / 100),
        };
        engine.AddTextLive(text);
        sessionBaseline = baseline; sessionRevision = revision;
        BeginEditing(text.Id, 0, captureBaseline: false);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (vm is null || engine is null || !TextMode) return;
        if (dragMode != DragMode.None && dragPointer == e.Pointer)
        {
            ApplyDrag(ToDocument(e.GetPosition(this)));
            e.Handled = true;
            return;
        }
        var point = e.GetPosition(this);
        var doc = ToDocument(point);
        Guid? previousHover = hoverId;
        hoverId = null;
        Cursor hoverCursor = CursorTool ? ArrowCursor : IBeamCursor;
        if (activeId is { } active && engine.GetText(active) is { } activeText)
        {
            var corner = HitHandle(activeText, point);
            if (corner != Corner.None) hoverCursor = CornerCursor(corner);
            else if (IsOnEdge(ScreenRect(activeText), point)) hoverCursor = MoveCursor;
            else if (CursorTool && TextBoxLayout.Bounds(activeText).Contains(doc.X, doc.Y)) hoverCursor = IBeamCursor;
        }
        if (hoverCursor == ArrowCursor && CursorTool)
        {
            var hit = FindTextAt(doc);
            if (hit is not null)
            {
                var rect = ScreenRect(hit);
                if (IsOnEdge(rect, point)) { hoverId = hit.Id; hoverCursor = MoveCursor; }
                else { hoverId = hit.Id; hoverCursor = IBeamCursor; }
            }
        }
        if (Cursor != hoverCursor) Cursor = hoverCursor;
        if (previousHover != hoverId) decoration.InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer.Type == PointerType.Touch && editing && activeId is { } touched && TextMode)
        {
            // Touch focus is assigned after the tap completes; restore editor focus on the next input turn.
            Dispatcher.UIThread.Post(() => { if (editing && activeId == touched && editor.IsVisible) editor.Focus(); }, DispatcherPriority.Input);
        }
        if (dragMode == DragMode.None || dragPointer != e.Pointer) return;
        ApplyDrag(ToDocument(e.GetPosition(this)));
        var mode = dragMode;
        Guid? id = activeId;
        dragMode = DragMode.None; dragPointer = null;
        e.Pointer.Capture(null);
        bool changed = CommitActive(removeIfEmpty: false);
        if (id is { } releasedId && engine?.GetText(releasedId) is not null)
        {
            if (vm?.SelectedTool.Name == "Tekst")
                BeginEditing(releasedId, null, captureBaseline: true);
            else
            {
                editing = false; editor.IsVisible = false;
                if (vm?.EditingTextId is not null) vm!.EditingTextId = null;
                sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision;
                Focus();
            }
        }
        UpdateEditorAndDecorations();
        if (changed) decoration.InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (dragMode == DragMode.None) return;
        // Commit the live drag; focus and capture can be taken away by a window deactivation.
        dragMode = DragMode.None; dragPointer = null;
        CommitActive(removeIfEmpty: false);
        UpdateEditorAndDecorations();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (hoverId is null) return;
        hoverId = null; decoration.InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (vm is not null && !editing && activeId is not null && (e.Key is Key.Delete or Key.Back))
        {
            DeleteActive(); e.Handled = true; return;
        }
        base.OnKeyDown(e);
    }

    private void DeleteActive()
    {
        if (vm is null || engine is null || activeId is not { } id || editing) return;
        engine.RemoveTextLive(id);
        bool changed = engine.CommitTextChange(sessionBaseline, sessionRevision);
        activeId = null; vm.SetActiveTextBox(false); CloseEditor();
        sessionBaseline = engine.CaptureTexts(); sessionRevision = engine.Revision;
        if (changed) vm.NotifyTextChanged(true);
        else vm.NotifyTextChanged(false);
        decoration.InvalidateVisual();
    }

    private void DrawDecorations(DrawingContext context)
    {
        if (vm is null || engine is null || !TextMode || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var dark = new SolidColorBrush(Color.FromArgb(230, 12, 18, 24));
        var light = Avalonia.Media.Brushes.White;
        // Fine dashed outline: a darker under-stroke for light backgrounds and a lighter
        // inner stroke for dark ones. Handles stay solid so the resize corners remain obvious.
        var dash = new DashStyle(new double[] { 4, 3 }, 0);
        var darkDash = new Pen(dark, 1.7, dash);
        var lightDash = new Pen(light, 0.9, dash);
        var hoverDark = new Pen(dark, 1.3, dash);
        var hoverLight = new Pen(light, 0.8, dash);
        var items = engine.TextObjects;
        foreach (var text in items)
        {
            bool active = text.Id == activeId;
            bool hovered = CursorTool && text.Id == hoverId && !active;
            if (!active && !hovered) continue;
            var rect = ScreenRect(text);
            if (hovered)
            {
                context.DrawRectangle(null, hoverDark, rect);
                context.DrawRectangle(null, hoverLight, rect);
                continue;
            }
            context.DrawRectangle(null, darkDash, rect);
            context.DrawRectangle(null, lightDash, rect);
            if (activeId is null) continue;
            foreach (var point in new[] { rect.TopLeft, rect.TopRight, rect.BottomLeft, rect.BottomRight })
            {
                var handle = new Rect(point.X - 3.5, point.Y - 3.5, 7, 7);
                context.DrawRectangle(light, new Pen(dark, 1.3), handle);
            }
        }
    }
}
