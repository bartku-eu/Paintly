using System.Runtime.InteropServices;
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
    private const int BaseTileSize = 512;
    private sealed class BaseTile(int x, int y, SKBitmap bitmap)
    {
        public int X { get; } = x;
        public int Y { get; } = y;
        public SKBitmap Bitmap { get; } = bitmap;
        public SKImage Image { get; set; } = SKImage.FromBitmap(bitmap);
    }
    private List<BaseTile>? baseTiles;
    private int baseCacheWidth, baseCacheHeight;
    private long baseCacheRevision = -1;
    private SKCanvas previewCanvas;
    private SKBitmap? brushPreview;
    private SKCanvas? brushPreviewCanvas;
    private int brushPreviewX, brushPreviewY;
    private SKPoint brushLastRaw;
    private float brushMargin = 32;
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
    public SKRect? DebugBrushBounds
    {
        get
        {
            lock (sync)
            {
                if (brushPreview is not null) return new SKRect(brushPreviewX, brushPreviewY, brushPreviewX + brushPreview.Width, brushPreviewY + brushPreview.Height);
                return brushStroke?.Bounds;
            }
        }
    }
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
    private static readonly byte[] CopyChunk = new byte[1024 * 1024];
    /// <summary>Fast raw premultiplied-pixel clone; SKBitmap.Copy is several times slower on Windows/Skia.</summary>
    private static SKBitmap CloneBitmap(SKBitmap source)
    {
        var next = new SKBitmap(source.Width, source.Height, source.ColorType, source.AlphaType);
        if (next.GetPixels() == IntPtr.Zero) { next.Dispose(); throw new OutOfMemoryException(); }
        if (next.RowBytes != source.RowBytes)
        {
            next.Dispose();
            return source.Copy() ?? throw new OutOfMemoryException();
        }
        var total = source.RowBytes * source.Height;
        var src = source.GetPixels();
        var dst = next.GetPixels();
        var offset = 0;
        while (offset < total)
        {
            var count = Math.Min(CopyChunk.Length, total - offset);
            Marshal.Copy(IntPtr.Add(src, offset), CopyChunk, 0, count);
            Marshal.Copy(CopyChunk, 0, IntPtr.Add(dst, offset), count);
            offset += count;
        }
        return next;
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
    private void Install(SKBitmap next, bool record = true, bool clearTexts = false, bool invalidateBaseCache = true)
    {
        SKBitmap? layer = null; SKCanvas? layerCanvas = null;
        try
        {
            if (next.Width != Width || next.Height != Height)
            { layer = CreateBitmap(next.Width, next.Height, SKColors.Transparent); layerCanvas = new SKCanvas(layer); }
        }
        catch { layerCanvas?.Dispose(); layer?.Dispose(); next.Dispose(); throw; }
        if (record) { Clear(redo); undo.AddLast(new State(bitmap, revision, CloneTexts())); revision = ++nextRevision; }
        bitmap = next; cachedImage?.Dispose(); cachedImage = null; if (invalidateBaseCache) ClearBaseCache();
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
                bitmap = state.Image; cachedImage?.Dispose(); cachedImage = null; ClearBaseCache();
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

    private void StartBrushPreview(byte opacity, bool erase)
    {
        ClearBrushStroke();
        active = true;
        composite.Color = SKColors.White.WithAlpha(opacity);
        composite.BlendMode = erase && EraseColor.Alpha == 0 ? SKBlendMode.DstOut : SKBlendMode.SrcOver;
    }

    /// <summary>Grows the brush-only preview surface to cover changed document pixels without clearing the full canvas-size preview.</summary>
    private void EnsureBrushPreview(SKRect required)
    {
        var docRect = new SKRect(0, 0, Width, Height);
        required.Intersect(docRect);
        if (required.Width <= 0 || required.Height <= 0) return;
        SKRect? existing = null;
        if (brushPreview is not null)
        {
            existing = new SKRect(brushPreviewX, brushPreviewY, brushPreviewX + brushPreview.Width, brushPreviewY + brushPreview.Height);
            if (existing.Value.Contains(required)) return;
        }
        var pad = Math.Max(32, brushMargin * 2);
        required.Inflate(pad, pad);
        required.Intersect(docRect);
        if (existing is { } old)
            required = new SKRect(MathF.Min(old.Left, required.Left), MathF.Min(old.Top, required.Top),
                MathF.Max(old.Right, required.Right), MathF.Max(old.Bottom, required.Bottom));
        var x = Math.Max(0, (int)MathF.Floor(required.Left));
        var y = Math.Max(0, (int)MathF.Floor(required.Top));
        var right = Math.Min(Width, (int)MathF.Ceiling(required.Right));
        var bottom = Math.Min(Height, (int)MathF.Ceiling(required.Bottom));
        if (right <= x || bottom <= y) return;

        var next = new SKBitmap(right - x, bottom - y, SKColorType.Bgra8888, SKAlphaType.Premul);
        SKCanvas? nextCanvas = null;
        try
        {
            if (next.GetPixels() == IntPtr.Zero) throw new OutOfMemoryException();
            next.Erase(SKColors.Transparent);
            nextCanvas = new SKCanvas(next);
            if (brushPreview is not null)
            {
                // Copy exact premultiplied bytes: canvas blending would round semi-transparent
                // texture pixels differently depending on how often the preview had to grow.
                var srcX = Math.Max(0, x - brushPreviewX);
                var srcY = Math.Max(0, y - brushPreviewY);
                var dstX = Math.Max(0, brushPreviewX - x);
                var dstY = Math.Max(0, brushPreviewY - y);
                var copyW = Math.Min(brushPreview.Width - srcX, next.Width - dstX);
                var copyH = Math.Min(brushPreview.Height - srcY, next.Height - dstY);
                if (copyW > 0 && copyH > 0)
                {
                    var srcBase = brushPreview.GetPixels();
                    var dstBase = next.GetPixels();
                    var srcStride = brushPreview.RowBytes;
                    var dstStride = next.RowBytes;
                    var bytes = copyW * 4;
                    var row = new byte[bytes];
                    for (var rowIndex = 0; rowIndex < copyH; rowIndex++)
                    {
                        Marshal.Copy(IntPtr.Add(srcBase, (srcY + rowIndex) * srcStride + srcX * 4), row, 0, bytes);
                        Marshal.Copy(row, 0, IntPtr.Add(dstBase, (dstY + rowIndex) * dstStride + dstX * 4), bytes);
                    }
                }
            }
            nextCanvas.Translate(-x, -y);
            if (ClipRegion is { } selection) { using var clip = selection.CreatePath(); nextCanvas.ClipPath(clip); }
        }
        catch { nextCanvas?.Dispose(); next.Dispose(); throw; }
        brushPreviewCanvas?.Dispose(); brushPreview?.Dispose();
        brushPreview = next; brushPreviewCanvas = nextCanvas;
        brushPreviewX = x; brushPreviewY = y;
    }

    private void EnsureBrushSegment(SKPoint from, SKPoint to)
    {
        var margin = brushMargin;
        EnsureBrushPreview(new SKRect(MathF.Min(from.X, to.X) - margin, MathF.Min(from.Y, to.Y) - margin,
            MathF.Max(from.X, to.X) + margin, MathF.Max(from.Y, to.Y) + margin));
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
            if (brushStroke is not null)
            {
                EnsureBrushSegment(brushLastRaw, point);
                brushLastRaw = point;
                brushStroke.Move(point, pressure);
            }
            else { previewCanvas.DrawLine(last, point, ink); last = point; }
        }
    }
    public void BeginBrush(SKPoint point, BrushKind kind, float size, SKColor color, byte opacity,
        float stabilization = 0, bool erase = false, int? seed = null, float pressure = 1, float maxLag = float.PositiveInfinity, string? special = null)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            StartBrushPreview(erase ? opacity : BrushCatalog.Get(kind).StrokeOpacity(opacity), erase);
            try
            {
                brushMargin = BrushCatalog.Get(kind).EffectiveSize(size) * .9f + 8f;
                brushLastRaw = point;
                EnsureBrushPreview(new SKRect(point.X - brushMargin, point.Y - brushMargin, point.X + brushMargin, point.Y + brushMargin));
                brushStroke = new BrushStroke(() => brushPreviewCanvas ?? throw new InvalidOperationException("Brush preview is not available."), kind, point, size,
                    erase && EraseColor.Alpha == 255 ? EraseColor : color, stabilization, seed ?? Random.Shared.Next(), pressure, maxLag, erase ? null : special);
            }
            catch { active = false; ClearBrushStroke(); throw; }
        }
    }
    public void FinishBrush(SKPoint point)
    {
        lock (sync)
        {
            if (!active || disposed) return;
            if (brushStroke is not null)
            {
                EnsureBrushSegment(brushLastRaw, point);
                brushLastRaw = point;
                brushStroke.Finish(point);
            }
            else Move(point);
        }
    }
    public void PulseBrush() { lock (sync) { if (active && !disposed) brushStroke?.Pulse(); } }
    private void ClearBrushStroke()
    {
        brushStroke?.Dispose(); brushStroke = null;
        brushPreviewCanvas?.Dispose(); brushPreviewCanvas = null;
        brushPreview?.Dispose(); brushPreview = null;
        brushPreviewX = brushPreviewY = 0;
    }
    public void Preview(Action<SKCanvas> draw, byte opacity = 255)
    {
        lock (sync) { StartPreview(opacity, false); draw(previewCanvas); }
    }
    private bool UpdateBaseCacheForBrush()
    {
        if (brushStroke is null || brushPreview is null || composite.BlendMode != SKBlendMode.SrcOver) return false;
        if (baseTiles is null || baseCacheRevision != revision) return false;
        try
        {
            var scaleX = (float)baseCacheWidth / Width;
            var scaleY = (float)baseCacheHeight / Height;
            var left = Math.Max(0, (int)MathF.Floor(brushPreviewX * scaleX) - 1);
            var top = Math.Max(0, (int)MathF.Floor(brushPreviewY * scaleY) - 1);
            var right = Math.Min(baseCacheWidth, (int)MathF.Ceiling((brushPreviewX + brushPreview.Width) * scaleX) + 1);
            var bottom = Math.Min(baseCacheHeight, (int)MathF.Ceiling((brushPreviewY + brushPreview.Height) * scaleY) + 1);
            var exact = baseCacheWidth == Width && baseCacheHeight == Height;
            using var previewImage = exact ? null : SKImage.FromBitmap(brushPreview);
            using var paint = new SKPaint { Color = composite.Color, BlendMode = composite.BlendMode };
            foreach (var tile in baseTiles)
            {
                var tileRight = tile.X + tile.Bitmap.Width;
                var tileBottom = tile.Y + tile.Bitmap.Height;
                if (tileRight <= left || tile.X >= right || tileBottom <= top || tile.Y >= bottom) continue;
                using (var canvas = new SKCanvas(tile.Bitmap))
                {
                    canvas.Translate(-tile.X, -tile.Y);
                    if (exact)
                    {
                        canvas.DrawBitmap(brushPreview, brushPreviewX, brushPreviewY, composite);
                    }
                    else
                    {
                        canvas.Scale(scaleX, scaleY);
                        canvas.DrawImage(previewImage!, new SKRect(0, 0, brushPreview.Width, brushPreview.Height),
                            new SKRect(brushPreviewX, brushPreviewY, brushPreviewX + brushPreview.Width, brushPreviewY + brushPreview.Height),
                            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), paint);
                    }
                }
                tile.Image.Dispose();
                tile.Image = SKImage.FromBitmap(tile.Bitmap);
            }
            return true;
        }
        catch { ClearBaseCache(); return false; }
    }

    public bool Commit()
    {
        lock (sync)
        {
            if (!active || disposed) return false;
            var next = CloneBitmap(bitmap);
            try
            {
                using var canvas = new SKCanvas(next);
                if (brushStroke is not null && brushPreview is not null) canvas.DrawBitmap(brushPreview, brushPreviewX, brushPreviewY, composite);
                else canvas.DrawBitmap(preview, 0, 0, composite);
            }
            catch { next.Dispose(); throw; }
            var cacheUpdated = UpdateBaseCacheForBrush();
            Install(next, invalidateBaseCache: !cacheUpdated);
            if (cacheUpdated && baseTiles is not null) baseCacheRevision = revision;
            return true;
        }
    }
    public void Cancel() { lock (sync) { active = false; ClearBrushStroke(); ClearMovePreview(); } }
    public SKBitmap Snapshot() { lock (sync) { ObjectDisposedException.ThrowIf(disposed, this); return CloneBitmap(bitmap); } }
    public void Edit(Action<SKCanvas> draw, bool clip = true)
    {
        lock (sync)
        {
            var next = CloneBitmap(bitmap);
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
    private void ClearBaseCache()
    {
        if (baseTiles is not null)
        {
            foreach (var tile in baseTiles) { tile.Image.Dispose(); tile.Bitmap.Dispose(); }
            baseTiles = null;
        }
        baseCacheWidth = baseCacheHeight = 0;
        baseCacheRevision = -1;
    }

    private IReadOnlyList<BaseTile> GetBaseTiles(float width, float height, int targetWidth, int targetHeight)
    {
        if (baseTiles is not null && baseCacheWidth == targetWidth && baseCacheHeight == targetHeight && baseCacheRevision == revision)
            return baseTiles;
        ClearBaseCache();
        using var full = new SKBitmap(targetWidth, targetHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (full.GetPixels() == IntPtr.Zero) throw new OutOfMemoryException();
        using (var canvas = new SKCanvas(full))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Save();
            canvas.Scale(targetWidth / width, targetHeight / height);
            canvas.DrawRect(0, 0, width, height, checker);
            canvas.Restore();
            cachedImage ??= SKImage.FromBitmap(bitmap);
            canvas.DrawImage(cachedImage, new SKRect(0, 0, Width, Height), new SKRect(0, 0, targetWidth, targetHeight),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
        }
        var tiles = new List<BaseTile>();
        try
        {
            var srcBase = full.GetPixels();
            var srcStride = full.RowBytes;
            for (var ty = 0; ty < targetHeight; ty += BaseTileSize)
            for (var tx = 0; tx < targetWidth; tx += BaseTileSize)
            {
                var tw = Math.Min(BaseTileSize, targetWidth - tx);
                var th = Math.Min(BaseTileSize, targetHeight - ty);
                var tileBitmap = new SKBitmap(tw, th, SKColorType.Bgra8888, SKAlphaType.Premul);
                if (tileBitmap.GetPixels() == IntPtr.Zero) { tileBitmap.Dispose(); throw new OutOfMemoryException(); }
                var dstBase = tileBitmap.GetPixels();
                var dstStride = tileBitmap.RowBytes;
                var bytes = tw * 4;
                var row = new byte[bytes];
                for (var y = 0; y < th; y++)
                {
                    Marshal.Copy(IntPtr.Add(srcBase, (ty + y) * srcStride + tx * 4), row, 0, bytes);
                    Marshal.Copy(row, 0, IntPtr.Add(dstBase, y * dstStride), bytes);
                }
                tiles.Add(new BaseTile(tx, ty, tileBitmap));
            }
            baseTiles = tiles; baseCacheWidth = targetWidth; baseCacheHeight = targetHeight; baseCacheRevision = revision;
            return baseTiles;
        }
        catch
        {
            foreach (var tile in tiles) { tile.Image.Dispose(); tile.Bitmap.Dispose(); }
            throw;
        }
    }

    public void Render(SKCanvas canvas, float width, float height, Guid? suppressTextId = null)
    {
        lock (sync)
        {
            if (disposed) return;
            var outerScale = MathF.Abs(canvas.TotalMatrix.ScaleX);
            if (!float.IsFinite(outerScale) || outerScale <= 0.01f) outerScale = 1;
            canvas.Save();
            try
            {
                var targetWidth = Math.Max(1, (int)MathF.Round(width * outerScale));
                var targetHeight = Math.Max(1, (int)MathF.Round(height * outerScale));
                var useCache = (long)targetWidth * targetHeight <= 8_000_000;
                if (useCache)
                {
                    var tiles = GetBaseTiles(width, height, targetWidth, targetHeight);
                    var invScale = 1f / outerScale;
                    foreach (var tile in tiles)
                    {
                        var tw = tile.Bitmap.Width;
                        var th = tile.Bitmap.Height;
                        canvas.DrawImage(tile.Image, new SKRect(0, 0, tw, th),
                            new SKRect(tile.X * invScale, tile.Y * invScale, (tile.X + tw) * invScale, (tile.Y + th) * invScale),
                            new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None));
                    }
                }
                else canvas.DrawRect(0, 0, width, height, checker);
                canvas.Scale(width / Width, height / Height);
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
                if (!useCache) { cachedImage ??= SKImage.FromBitmap(bitmap); canvas.DrawImage(cachedImage, 0, 0); }
                RenderMovePreview(canvas);
                if (active)
                {
                    SKBitmap? source = brushStroke is not null ? brushPreview : preview;
                    var sourceX = brushStroke is not null ? brushPreviewX : 0;
                    var sourceY = brushStroke is not null ? brushPreviewY : 0;
                    if (source is not null)
                    {
                        if (!needsLayer && previewBounds is { } clipBounds) { canvas.Save(); canvas.ClipRect(clipBounds); canvas.DrawBitmap(source, sourceX, sourceY, composite); canvas.Restore(); }
                        else canvas.DrawBitmap(source, sourceX, sourceY, composite);
                    }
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
            ClearBrushStroke(); ClearMovePreview(); Clear(undo); Clear(redo); cachedImage?.Dispose(); ClearBaseCache(); previewCanvas.Dispose(); preview.Dispose(); bitmap.Dispose();
            ink.Dispose(); composite.Dispose(); checker.Shader?.Dispose(); checker.Dispose();
        }
    }
}




