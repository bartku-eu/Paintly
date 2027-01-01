using SkiaSharp;
using Paintly.Brushes;
namespace Paintly.Drawing;

/// <summary>Owns a single raster, transient stroke, and bounded snapshots. Independent of UI.</summary>
public sealed partial class RasterDocument : IDisposable
{
    public const long MaxPixels = 16_777_216;
    private readonly object sync = new();
    private SKBitmap bitmap, preview;
    private SKImage? cachedImage;
    private SKCanvas previewCanvas;
    private readonly SKPaint ink = new() { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
    private readonly SKPaint composite = new();
    private readonly SKPaint checker = CreateChecker();
    private SKPoint last;
    private bool active, disposed;
    private BrushStroke? brushStroke;
    private long revision, nextRevision;
    private readonly LinkedList<State> undo = new(), redo = new();
    private sealed record State(SKBitmap? Image, long Revision, TextObject[] Texts);
    public SKColor EraseColor { get; }
    public long HistoryBudget { get; }
    public long HistoryBytes { get { lock (sync) return undo.Concat(redo).Sum(s => (long)(s.Image?.ByteCount ?? 0)); } }
    public long Revision { get { lock (sync) return revision; } }
    public bool CanUndo { get { lock (sync) return undo.Count > 0; } }
    public bool CanRedo { get { lock (sync) return redo.Count > 0; } }
    public int Width => bitmap.Width;
    public int Height => bitmap.Height;
    public SelectionRegion? ClipRegion { get; set; }
    public bool HasStroke { get { lock (sync) return active; } }
    public bool TryGetBrushDebug(out SKPoint tip, out int stamps, out SKRect bounds)
    {
        lock (sync)
        {
            if (brushStroke is null) { tip = default; stamps = 0; bounds = default; return false; }
            tip = brushStroke.TipPosition; stamps = brushStroke.StampCount; bounds = brushStroke.Bounds; return true;
        }
    }
    public SKRect? DebugBrushBounds { get { lock (sync) return brushStroke?.Bounds; } }
    private static SKPaint CreateChecker()
    {
        using var tile = new SKBitmap(32, 32);
        using (var canvas = new SKCanvas(tile))
        using (var paint = new SKPaint { Color = new SKColor(218, 222, 228) })
        { canvas.Clear(SKColors.White); canvas.DrawRect(0, 0, 16, 16, paint); canvas.DrawRect(16, 16, 16, 16, paint); }
        return new SKPaint { Shader = SKShader.CreateBitmap(tile, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat) };
    }
    public static void ValidateSize(int width, int height)
    {
        if (width < 1 || height < 1 || width > 16384 || height > 16384 || (long)width * height > MaxPixels)
            throw new ArgumentException("Wymiary: 1–16384 px na bok i do 16 777 216 pikseli łącznie.");
    }
    public RasterDocument(int width, int height, SKColor background, long historyBudget = 128L * 1024 * 1024)
        : this(CreateBitmap(width, height, background), historyBudget, background.Alpha==255 ? background : SKColors.Transparent) { }
    public RasterDocument(SKBitmap source, long historyBudget = 128L * 1024 * 1024, SKColor? eraseColor = null)
    {
        bitmap = source; EraseColor = eraseColor ?? DetectEraseColor(source); HistoryBudget = Math.Max(0, historyBudget);
        try { ValidateSize(source.Width, source.Height); preview = CreateBitmap(Width, Height, SKColors.Transparent); previewCanvas = new SKCanvas(preview); }
        catch { previewCanvas?.Dispose(); preview?.Dispose(); source.Dispose(); ink.Dispose(); composite.Dispose(); checker.Shader?.Dispose(); checker.Dispose(); throw; }
    }
    private static SKColor DetectEraseColor(SKBitmap source)
    {
        if(source.AlphaType==SKAlphaType.Opaque) return SKColors.White;
        if(source.ColorType is SKColorType.Bgra8888 or SKColorType.Rgba8888)
        {
            var pixels=source.GetPixelSpan(); int stride=source.RowBytes;
            for(int y=0;y<source.Height;y++) for(int x=0;x<source.Width;x++) if(pixels[y*stride+x*4+3]<255) return SKColors.Transparent;
            return SKColors.White;
        }
        for(int y=0;y<source.Height;y++) for(int x=0;x<source.Width;x++) if(source.GetPixel(x,y).Alpha<255) return SKColors.Transparent;
        return SKColors.White;
    }
    private static SKBitmap CreateBitmap(int width, int height, SKColor background)
    {
        ValidateSize(width, height);
        var image = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (image.GetPixels() == IntPtr.Zero) { image.Dispose(); throw new OutOfMemoryException(); }
        image.Erase(background); return image;
    }
    private static void Clear(LinkedList<State> list) { foreach (var s in list) s.Image?.Dispose(); list.Clear(); }
    private void TrimHistory()
    {
        while (HistoryBytes > HistoryBudget || undo.Count + redo.Count > 100)
        {
            var list = undo.Count > 0 ? undo : redo;
            var state = list.First!; list.RemoveFirst(); state.Value.Image?.Dispose();
        }
    }
    private void Install(SKBitmap next, bool record = true, bool clearTexts = false)
    {
        SKBitmap? layer = null; SKCanvas? layerCanvas = null;
        try
        {
            if (next.Width != Width || next.Height != Height)
            { layer = CreateBitmap(next.Width, next.Height, SKColors.Transparent); layerCanvas = new SKCanvas(layer); }
        }
        catch { layerCanvas?.Dispose(); layer?.Dispose(); next.Dispose(); throw; }
        if (record) { Clear(redo); undo.AddLast(new State(bitmap, revision, CloneTexts())); revision = ++nextRevision; }
        bitmap = next; cachedImage?.Dispose(); cachedImage = null;
        if (layer is not null) { previewCanvas.Dispose(); preview.Dispose(); preview = layer; previewCanvas = layerCanvas!; }
        if (clearTexts) textObjects.Clear();
        active = false; ClearBrushStroke(); ClearMovePreview(); TrimHistory();
    }
    public bool Undo() => Navigate(undo, redo);
    public bool Redo() => Navigate(redo, undo);
    private bool Navigate(LinkedList<State> from, LinkedList<State> to)
    {
        lock (sync)
        {
            if (from.Last is not { } node) return false;
            var state = node.Value;
            // Allocate dimension-dependent resources before changing ownership or history.
            SKBitmap? layer = null; SKCanvas? layerCanvas = null;
            if (state.Image is not null)
            {
                layer = CreateBitmap(state.Image.Width, state.Image.Height, SKColors.Transparent);
                try { layerCanvas = new SKCanvas(layer); } catch { layer.Dispose(); throw; }
            }
            // A text-only state keeps the same raster; the opposite stack must not own a second reference to it.
            from.RemoveLast(); to.AddLast(new State(state.Image is null ? null : bitmap, revision, CloneTexts()));
            if (state.Image is not null)
            {
                bitmap = state.Image; cachedImage?.Dispose(); cachedImage = null;
                previewCanvas.Dispose(); preview.Dispose(); preview = layer!; previewCanvas = layerCanvas!;
            }
            SetTextsLocked(state.Texts); revision = state.Revision;
            active = false; ClearBrushStroke(); ClearMovePreview(); TrimHistory(); return true;
        }
    }
    private void StartPreview(byte opacity, bool erase)
    {
        ClearBrushStroke();
        previewCanvas.RestoreToCount(1); previewCanvas.Clear(SKColors.Transparent);
        previewCanvas.Save();
        if (ClipRegion is { } selection) { using var clip = selection.CreatePath(); previewCanvas.ClipPath(clip); }
        active = true;
        composite.Color = SKColors.White.WithAlpha(opacity);
        composite.BlendMode = erase && EraseColor.Alpha==0 ? SKBlendMode.DstOut : SKBlendMode.SrcOver;
    }
    public void Begin(SKPoint point, float size, SKColor color, byte opacity, bool erase = false)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            StartPreview(opacity, erase); last = point;
            ink.Color = (erase && EraseColor.Alpha==255 ? EraseColor : color).WithAlpha(255); ink.StrokeWidth = Math.Clamp(size, 1, 150);
            previewCanvas.DrawCircle(point, ink.StrokeWidth / 2, ink);
        }
    }
    public void Move(SKPoint point, float pressure = 1)
    {
        lock (sync)
        {
            if (!active || disposed) return;
            if (brushStroke is not null) brushStroke.Move(point, pressure);
            else { previewCanvas.DrawLine(last, point, ink); last = point; }
        }
    }
    public void BeginBrush(SKPoint point, BrushKind kind, float size, SKColor color, byte opacity,
        float stabilization = 0, bool erase = false, int? seed = null, float pressure = 1, float maxLag = float.PositiveInfinity, string? special = null)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            StartPreview(erase ? opacity : BrushCatalog.Get(kind).StrokeOpacity(opacity), erase);
            try { brushStroke = new BrushStroke(previewCanvas, kind, point, size,
                erase && EraseColor.Alpha == 255 ? EraseColor : color, stabilization, seed ?? Random.Shared.Next(), pressure, maxLag, erase ? null : special); }
            catch { active = false; throw; }
        }
    }
    public void FinishBrush(SKPoint point)
    {
        lock (sync) { if (!active || disposed) return; if (brushStroke is not null) brushStroke.Finish(point); else Move(point); }
    }
    public void PulseBrush() { lock (sync) { if (active && !disposed) brushStroke?.Pulse(); } }
    private void ClearBrushStroke() { brushStroke?.Dispose(); brushStroke = null; }
    public void Preview(Action<SKCanvas> draw, byte opacity = 255)
    {
        lock (sync) { StartPreview(opacity, false); draw(previewCanvas); }
    }
    public bool Commit()
    {
        lock (sync)
        {
            if (!active || disposed) return false;
            var next = bitmap.Copy() ?? throw new OutOfMemoryException();
            try { using var canvas = new SKCanvas(next); canvas.DrawBitmap(preview, 0, 0, composite); }
            catch { next.Dispose(); throw; }
            Install(next); return true;
        }
    }
    public void Cancel() { lock (sync) { active = false; ClearBrushStroke(); ClearMovePreview(); } }
    public SKBitmap Snapshot() { lock (sync) { ObjectDisposedException.ThrowIf(disposed, this); return bitmap.Copy() ?? throw new OutOfMemoryException(); } }
    public void Edit(Action<SKCanvas> draw, bool clip = true)
    {
        lock (sync)
        {
            var next = bitmap.Copy() ?? throw new OutOfMemoryException();
            try
            {
                using var canvas = new SKCanvas(next);
                if (clip && ClipRegion is { } region) { using var path = region.CreatePath(); canvas.ClipPath(path); }
                draw(canvas);
            }
            catch { next.Dispose(); throw; }
            Install(next);
        }
    }
    public void Render(SKCanvas canvas, float width, float height, Guid? suppressTextId = null)
    {
        lock (sync)
        {
            if (disposed) return;
            canvas.Save();
            try
            {
                canvas.DrawRect(0, 0, width, height, checker);
                canvas.Scale(width / Width, height / Height);
                cachedImage ??= SKImage.FromBitmap(bitmap);
                SKRect? previewBounds = null;
                if (active && brushStroke is not null)
                {
                    var b = brushStroke.Bounds; b.Intersect(new SKRect(0, 0, Width, Height));
                    if (b.Width > 0 && b.Height > 0) previewBounds = b;
                }
                bool needsLayer = (active && composite.BlendMode == SKBlendMode.DstOut) || movingPixels is not null;
                if (needsLayer)
                {
                    canvas.Save();
                    if (previewBounds is { } layerBounds) canvas.ClipRect(layerBounds);
                    canvas.SaveLayer();
                }
                canvas.DrawImage(cachedImage, 0, 0);
                RenderMovePreview(canvas);
                if (active)
                {
                    if (!needsLayer && previewBounds is { } clipBounds) { canvas.Save(); canvas.ClipRect(clipBounds); canvas.DrawBitmap(preview, 0, 0, composite); canvas.Restore(); }
                    else canvas.DrawBitmap(preview, 0, 0, composite);
                }
                if (needsLayer) { canvas.Restore(); canvas.Restore(); }
                DrawTextsLocked(canvas, suppressTextId);
            }
            finally { canvas.Restore(); }
        }
    }
    public void Dispose()
    {
        lock (sync)
        {
            if (disposed) return; disposed = true;
            ClearBrushStroke(); ClearMovePreview(); Clear(undo); Clear(redo); cachedImage?.Dispose(); previewCanvas.Dispose(); preview.Dispose(); bitmap.Dispose();
            ink.Dispose(); composite.Dispose(); checker.Shader?.Dispose(); checker.Dispose();
        }
    }
}




