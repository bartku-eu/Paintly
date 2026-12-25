using SkiaSharp;
using System.Runtime.InteropServices;
namespace Paintly.Drawing;
public sealed class SelectionRegion
{
    private readonly SKPath template;
    private readonly bool[]? mask;
    private readonly int maskWidth, maskHeight;
    private SelectionRegion(SKPath template, bool[]? mask = null, int maskWidth = 0, int maskHeight = 0)
    { this.template = template; this.mask = mask; this.maskWidth = maskWidth; this.maskHeight = maskHeight; }
    public SelectionRegion(IEnumerable<SKPoint> points)
    {
        var pts = points.ToArray();
        template = new SKPath(); template.AddPoly(pts, true);
    }
    public static SelectionRegion Rectangle(SKPoint a, SKPoint b) => new([new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y)), new(Math.Max(a.X,b.X),Math.Min(a.Y,b.Y)), new(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)), new(Math.Min(a.X,b.X),Math.Max(a.Y,b.Y))]);
    public static SelectionRegion FromMask(bool[] mask, int width, int height)
    {
        var path = BuildMaskPath(mask, width, height);
        return new(path, (bool[])mask.Clone(), width, height);
    }
    private static SKPath BuildMaskPath(bool[] mask, int width, int height)
    {
        // Directed unit edges with filled pixels on the right; following them yields closed
        // contours for the outside and every hole, filled with EvenOdd.
        var edges = new Dictionary<int, List<int>>();
        void Add(int x0, int y0, int x1, int y1)
        {
            int from = y0 * (width + 1) + x0, to = y1 * (width + 1) + x1;
            if (!edges.TryGetValue(from, out var list)) edges[from] = list = new List<int>(2);
            list.Add(to);
        }
        bool At(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && mask[y * width + x];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            if (!At(x, y)) continue;
            if (!At(x, y - 1)) Add(x, y, x + 1, y);
            if (!At(x + 1, y)) Add(x + 1, y, x + 1, y + 1);
            if (!At(x, y + 1)) Add(x + 1, y + 1, x, y + 1);
            if (!At(x - 1, y)) Add(x, y + 1, x, y);
        }
        var path = new SKPath { FillType = SKPathFillType.EvenOdd };
        foreach (int start in edges.Keys.ToArray())
        {
            while (edges.TryGetValue(start, out var startList) && startList.Count > 0)
            {
                int current = start;
                path.MoveTo(current % (width + 1), current / (width + 1));
                for (int guard = 0; guard <= mask.Length * 4 + 8; guard++)
                {
                    if (!edges.TryGetValue(current, out var outgoing) || outgoing.Count == 0) break;
                    int next = outgoing[^1]; outgoing.RemoveAt(outgoing.Count - 1);
                    path.LineTo(next % (width + 1), next / (width + 1));
                    current = next;
                    if (current == start) break;
                }
                path.Close();
            }
        }
        return path;
    }
    public SKPath CreatePath() => new(template);
    public SelectionRegion Offset(float x, float y)
    {
        if (mask is not null)
        {
            int dx = (int)MathF.Round(x), dy = (int)MathF.Round(y);
            var shifted = new bool[mask.Length];
            for (int py = 0; py < maskHeight; py++)
            {
                int sy = py - dy; if (sy < 0 || sy >= maskHeight) continue;
                for (int px = 0; px < maskWidth; px++)
                {
                    int sx = px - dx; if (sx < 0 || sx >= maskWidth) continue;
                    shifted[py * maskWidth + px] = mask[sy * maskWidth + sx];
                }
            }
            return FromMask(shifted, maskWidth, maskHeight);
        }
        var moved = new SKPath(template);
        var matrix = SKMatrix.CreateTranslation(x, y);
        moved.Transform(matrix);
        return new SelectionRegion(ClonePath(moved));
    }
    public SelectionRegion Transformed(SKMatrix matrix)
    {
        var moved = new SKPath(template);
        moved.Transform(matrix);
        return new SelectionRegion(ClonePath(moved));
    }
    private static SKPath ClonePath(SKPath path) => new(path);
    public SKRectI Bounds(int width, int height)
    {
        var b = template.Bounds;
        return new(Math.Clamp((int)Math.Floor(b.Left),0,width),Math.Clamp((int)Math.Floor(b.Top),0,height),Math.Clamp((int)Math.Ceiling(b.Right),0,width),Math.Clamp((int)Math.Ceiling(b.Bottom),0,height));
    }
    public bool Contains(SKPoint point)
    {
        if (mask is not null)
        {
            int x = (int)MathF.Floor(point.X), y = (int)MathF.Floor(point.Y);
            return x >= 0 && y >= 0 && x < maskWidth && y < maskHeight && mask[y * maskWidth + x];
        }
        using var path = CreatePath();
        return path.Contains(point.X, point.Y);
    }
    public bool[] ToMask(int width, int height)
    {
        if (mask is not null && maskWidth == width && maskHeight == height) return (bool[])mask.Clone();
        var bits = new bool[width * height];
        using var bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Transparent);
            using var paint = new SKPaint { Color = SKColors.White, Style = SKPaintStyle.Fill, IsAntialias = false };
            using var path = CreatePath();
            canvas.DrawPath(path, paint);
        }
        var pixels = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(bitmap.GetPixelSpan());
        int stride = bitmap.RowBytes / 4;
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            bits[y * width + x] = (pixels[y * stride + x] >> 24) != 0;
        return bits;
    }
    public static SelectionRegion? CombineMask(SelectionRegion? existing, bool[] incoming, int width, int height, bool subtract)
    {
        if (existing is null)
        {
            if (subtract || !incoming.Any(v => v)) return null;
            return FromMask(incoming, width, height);
        }
        var baseMask = existing.ToMask(width, height);
        var result = new bool[width * height];
        bool any = false;
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = subtract ? baseMask[i] && !incoming[i] : baseMask[i] || incoming[i];
            any |= result[i];
        }
        return any ? FromMask(result, width, height) : null;
    }
}
public enum ImageTransform { RotateRight, RotateLeft, Rotate180, FlipHorizontal, FlipVertical }
public sealed partial class RasterDocument
{
    public SKColor Sample(int x, int y) { lock (sync) return bitmap.GetPixel(Math.Clamp(x,0,Width-1),Math.Clamp(y,0,Height-1)); }
    public void Resize(int width, int height)
    {
        ValidateSize(width,height);
        lock (sync)
        {
            var next = CreateBitmap(width,height,SKColors.Transparent);
            bool flatten = textObjects.Count > 0;
            try
            {
                using var source = flatten ? CompositeBitmapLocked() : null;
                using var canvas = new SKCanvas(next); using var image = SKImage.FromBitmap(source ?? bitmap);
                canvas.DrawImage(image, new SKRect(0,0,width,height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
            }
            catch { next.Dispose(); throw; }
            Install(next, clearTexts: flatten);
        }
    }
    public void Transform(ImageTransform transform)
    {
        lock (sync)
        {
            bool quarter = transform is ImageTransform.RotateRight or ImageTransform.RotateLeft;
            int w = quarter ? Height : Width, h = quarter ? Width : Height;
            var next = CreateBitmap(w,h,SKColors.Transparent);
            bool flatten = textObjects.Count > 0;
            try
            {
                using var source = flatten ? CompositeBitmapLocked() : null;
                using var canvas = new SKCanvas(next);
                switch (transform)
                {
                    case ImageTransform.RotateRight: canvas.Translate(w,0); canvas.RotateDegrees(90); break;
                    case ImageTransform.RotateLeft: canvas.Translate(0,h); canvas.RotateDegrees(-90); break;
                    case ImageTransform.Rotate180: canvas.Translate(w,h); canvas.RotateDegrees(180); break;
                    case ImageTransform.FlipHorizontal: canvas.Translate(w,0); canvas.Scale(-1,1); break;
                    case ImageTransform.FlipVertical: canvas.Translate(0,h); canvas.Scale(1,-1); break;
                }
                canvas.DrawBitmap(source ?? bitmap,0,0);
            }
            catch { next.Dispose(); throw; }
            Install(next, clearTexts: flatten);
        }
    }
    public SKBitmap Extract(SelectionRegion? selection)
    {
        lock (sync) return ExtractFrom(bitmap, selection);
    }
    private SKBitmap ExtractFrom(SKBitmap source, SelectionRegion? selection)
    {
        var bounds = selection?.Bounds(source.Width,source.Height) ?? new SKRectI(0,0,source.Width,source.Height);
        if (bounds.Width < 1 || bounds.Height < 1) throw new ArgumentException("Zaznaczenie jest puste.");
        var result = CreateBitmap(bounds.Width,bounds.Height,SKColors.Transparent);
        try
        {
            using var canvas = new SKCanvas(result); canvas.Translate(-bounds.Left,-bounds.Top);
            if (selection is not null) { using var clip = selection.CreatePath(); canvas.ClipPath(clip); }
            canvas.DrawBitmap(source,0,0); return result;
        }
        catch { result.Dispose(); throw; }
    }
    public void Delete(SelectionRegion? selection)
    {
        Edit(canvas => { using var paint = new SKPaint { BlendMode = SKBlendMode.Src, Color=EraseColor }; if (selection is null) canvas.DrawRect(0,0,Width,Height,paint); else { using var path = selection.CreatePath(); canvas.DrawPath(path,paint); } },false);
    }
    public void MoveSelection(SelectionRegion selection, int dx, int dy, bool alphaOnly = false, SKColor? transparentKey = null)
    {
        lock (sync)
        {
            var key = (transparentKey ?? SKColors.White);
            using var part = alphaOnly ? ExtractContent(selection, key) : Extract(selection); var b = selection.Bounds(Width,Height);
            var clear = alphaOnly && EraseColor.Alpha == 255 ? key.WithAlpha(255) : EraseColor;
            Edit(canvas => { using var paint = new SKPaint { BlendMode = SKBlendMode.Src, Color=clear }; using var path = selection.CreatePath(); canvas.DrawPath(path,paint); canvas.DrawBitmap(part,b.Left+dx,b.Top+dy); },false);
        }
    }
    private SKBitmap? movingPixels;
    private SelectionRegion? movingRegion;
    private SKRectI movingBounds;
    private SKColor movingClear;
    private int moveX,moveY;
    public void BeginMovePreview(SelectionRegion region, bool alphaOnly = false, SKColor? transparentKey = null)
    {
        lock(sync)
        {
            ClearMovePreview();
            var key = transparentKey ?? SKColors.White;
            movingPixels = alphaOnly ? ExtractContent(region, key) : Extract(region);
            movingRegion = region; movingBounds = region.Bounds(Width,Height); moveX=moveY=0;
            movingClear = alphaOnly && EraseColor.Alpha == 255 ? key.WithAlpha(255) : EraseColor;
        }
    }
    /// <summary>Extracts visible elements only: transparent pixels and the secondary/key background colour are excluded so moving does not drag the background.</summary>
    private SKBitmap ExtractContent(SelectionRegion selection, SKColor key)
    {
        var part = Extract(selection);
        for (int y = 0; y < part.Height; y++) for (int x = 0; x < part.Width; x++)
        {
            var c = part.GetPixel(x,y);
            if (c.Alpha == 0 || c.Red == key.Red && c.Green == key.Green && c.Blue == key.Blue && c.Alpha == key.Alpha)
                part.SetPixel(x,y,SKColors.Transparent);
        }
        return part;
    }
    public void UpdateMovePreview(int dx,int dy) { lock(sync) { moveX=dx; moveY=dy; } }
    private void ClearMovePreview() { movingPixels?.Dispose(); movingPixels=null; movingRegion=null; }
    private void RenderMovePreview(SKCanvas canvas)
    {
        if(movingPixels is null || movingRegion is null) return;
        using var path=movingRegion.CreatePath();
        using var erase=new SKPaint { Color=movingClear,BlendMode=SKBlendMode.Src };
        canvas.DrawPath(path,erase); canvas.DrawBitmap(movingPixels,movingBounds.Left+moveX,movingBounds.Top+moveY);
    }
    /// <summary>Rotates or flips only the selected pixels around the selection centre; returns the transformed selection.</summary>
    public SelectionRegion TransformSelection(SelectionRegion selection, ImageTransform transform)
    {
        lock (sync)
        {
            var b = selection.Bounds(Width,Height);
            if (b.Width < 1 || b.Height < 1) throw new ArgumentException("Zaznaczenie jest puste.");
            using var composite = CompositeBitmapLocked();
            var next = bitmap.Copy() ?? throw new OutOfMemoryException();
            SKBitmap? layer = null;
            try
            {
                var clear = EraseColor;
                float cx = b.Left + b.Width / 2f, cy = b.Top + b.Height / 2f;
                SKMatrix matrix = transform switch
                {
                    ImageTransform.RotateRight => new SKMatrix(0,-1,cx+cy, 1,0,cy-cx, 0,0,1),
                    ImageTransform.RotateLeft => new SKMatrix(0,1,cx-cy, -1,0,cy+cx, 0,0,1),
                    ImageTransform.Rotate180 => new SKMatrix(-1,0,2*cx, 0,-1,2*cy, 0,0,1),
                    ImageTransform.FlipHorizontal => new SKMatrix(-1,0,2*cx, 0,1,0, 0,0,1),
                    ImageTransform.FlipVertical => new SKMatrix(1,0,0, 0,-1,2*cy, 0,0,1),
                    _ => SKMatrix.Identity
                };
                var updated = selection.Transformed(matrix);
                // Lift only the selected content (including text inside the selection), then
                // paste it through the transformed outline. Texts outside the selection stay editable.
                layer = CreateBitmap(Width, Height, SKColors.Transparent);
                using (var layerCanvas = new SKCanvas(layer))
                using (var oldPath = selection.CreatePath())
                {
                    layerCanvas.ClipPath(oldPath, SKClipOperation.Intersect, true);
                    layerCanvas.DrawBitmap(composite, 0, 0);
                }
                using (var canvas = new SKCanvas(next))
                {
                    using (var oldPath = selection.CreatePath())
                    using (var clearPaint = new SKPaint { BlendMode = SKBlendMode.Src, Color = clear, Style = SKPaintStyle.Fill })
                    {
                        canvas.Save(); canvas.ClipPath(oldPath, SKClipOperation.Intersect, true); canvas.DrawRect(0,0,Width,Height,clearPaint); canvas.Restore();
                    }
                    using (var newPath = updated.CreatePath())
                    {
                        canvas.Save();
                        canvas.ClipPath(newPath, SKClipOperation.Intersect, true);
                        var m = matrix; canvas.Concat(in m);
                        canvas.DrawBitmap(layer, 0, 0);
                        canvas.Restore();
                    }
                }
                var selectionBounds = new SKRect(b.Left, b.Top, b.Right, b.Bottom);
                var affected = textObjects.Where(t => { var tb = TextBoxLayout.Bounds(t); return tb.Left < selectionBounds.Right && tb.Right > selectionBounds.Left && tb.Top < selectionBounds.Bottom && tb.Bottom > selectionBounds.Top; }).Select(t => t.Id).ToHashSet();
                Install(next, clearTexts: false);
                next = null!;
                if (affected.Count > 0) textObjects.RemoveAll(t => affected.Contains(t.Id));
                return updated;
            }
            finally { layer?.Dispose(); next?.Dispose(); }
        }
    }
    /// <summary>Returns a pixel mask of the connected (or all) colours matching the sampled point within tolerance. Uses the composited image including text.</summary>
    public bool[] MagicWandMask(int x, int y, int tolerance, bool contiguous)
    {
        lock (sync)
        {
            using var source = CompositeBitmapLocked();
            int w = source.Width, h = source.Height;
            x = Math.Clamp(x, 0, w - 1); y = Math.Clamp(y, 0, h - 1);
            tolerance = Math.Clamp(tolerance, 0, 255);
            var target = source.GetPixel(x, y);
            var result = new bool[w * h];
            bool Match(int px, int py)
            {
                var c = source.GetPixel(px, py);
                return Math.Abs(c.Red - target.Red) <= tolerance && Math.Abs(c.Green - target.Green) <= tolerance
                    && Math.Abs(c.Blue - target.Blue) <= tolerance && Math.Abs(c.Alpha - target.Alpha) <= tolerance;
            }
            if (!contiguous)
            {
                for (int py = 0; py < h; py++) for (int px = 0; px < w; px++) result[py * w + px] = Match(px, py);
                return result;
            }
            var stack = new Stack<int>();
            var queued = new bool[w * h];
            int start = y * w + x;
            stack.Push(start); queued[start] = true;
            while (stack.TryPop(out int i))
            {
                int px = i % w, py = i / w;
                if (!Match(px, py)) continue;
                result[i] = true;
                if (px > 0 && !queued[i - 1]) { queued[i - 1] = true; stack.Push(i - 1); }
                if (px + 1 < w && !queued[i + 1]) { queued[i + 1] = true; stack.Push(i + 1); }
                if (py > 0 && !queued[i - w]) { queued[i - w] = true; stack.Push(i - w); }
                if (py + 1 < h && !queued[i + w]) { queued[i + w] = true; stack.Push(i + w); }
            }
            return result;
        }
    }
    public void Paste(SKBitmap image, int x, int y) => Edit(canvas => canvas.DrawBitmap(image,x,y),false);
    public void Crop(SelectionRegion selection)
    {
        lock(sync)
        {
            if(textObjects.Count==0) { Install(Extract(selection)); return; }
            using var composite=CompositeBitmapLocked();
            var cropped=ExtractFrom(composite, selection);
            Install(cropped, clearTexts:true);
        }
    }
    // Scanline fill uses a visited bitmap and a stack of spans, rather than a queue of millions of pixels.
    public bool FloodFill(int x,int y,SKColor color,byte opacity,int tolerance)
    {
        // Work on an immutable snapshot outside the render lock. Only the final installation is locked.
        using var source=Snapshot();
        int width=source.Width,height=source.Height;
        var region=ClipRegion;
        if(x<0 || y<0 || x>=width || y>=height || (region is not null && !region.Contains(new(x,y)))) return false;
        var target=source.GetPixel(x,y); tolerance=Math.Clamp(tolerance,0,255);
        if(target==color && opacity==255) return false;
        var result=source.Copy() ?? throw new OutOfMemoryException();
        try
        {
        // The normal engine format is BGRA8888. Span access also supports RGBA and padded rows.
        // Uncommon imported formats are converted once, rather than crossing the native API per pixel.
        SKBitmap? canonical=null;
        if(source.ColorType is not (SKColorType.Bgra8888 or SKColorType.Rgba8888) || source.AlphaType==SKAlphaType.Unpremul)
        {
            canonical=CreateBitmap(width,height,SKColors.Transparent);
            using var canvas=new SKCanvas(canonical); canvas.DrawBitmap(source,0,0);
        }
        using var converted=canonical;
        var input=converted??source;
        var pixels=MemoryMarshal.Cast<byte,uint>(input.GetPixelSpan()); int stride=input.RowBytes/4;
        bool opaque=input.AlphaType==SKAlphaType.Opaque;
        uint Packed(SKColor c)
        {
            uint a=c.Alpha;
            uint r=(c.Red*a+127)/255,g=(c.Green*a+127)/255,b=(c.Blue*a+127)/255;
            return a<<24 | g<<8 | (input.ColorType==SKColorType.Rgba8888?r | b<<16:b | r<<16);
        }
        uint targetPixel=pixels[y*stride+x] | (opaque?0xff000000u:0);
        uint fillPixel=Packed(color.WithAlpha(opacity)), boundaryColor=Packed(color);
        var visited=new System.Collections.BitArray(width*height);
        var spans=new Stack<(int X,int Y)>(); spans.Push((x,y));
        using var clip=region?.CreatePath();
        bool Matches(int px,int py,ReadOnlySpan<uint> buffer)
        {
            if(visited[py*width+px] || (clip is not null && !clip.Contains(px+.5f,py+.5f))) return false;
            uint c=buffer[py*stride+px] | (opaque?0xff000000u:0);
            return Math.Abs((int)(c&255)-(int)(targetPixel&255))<=tolerance
                && Math.Abs((int)((c>>8)&255)-(int)((targetPixel>>8)&255))<=tolerance
                && Math.Abs((int)((c>>16)&255)-(int)((targetPixel>>16)&255))<=tolerance
                && Math.Abs((int)(c>>24)-(int)(targetPixel>>24))<=tolerance;
        }
        while(spans.TryPop(out var seed))
        {
            if(!Matches(seed.X,seed.Y,pixels)) continue;
            int left=seed.X,right=seed.X;
            while(left>0 && Matches(left-1,seed.Y,pixels)) left--;
            while(right+1<width && Matches(right+1,seed.Y,pixels)) right++;
            for(int px=left;px<=right;px++) { visited[seed.Y*width+px]=true; }
            for(int side=-1;side<=1;side+=2)
            {
                int row=seed.Y+side;
                if(row<0 || row>=height) continue;
                bool inSpan=false;
                for(int px=left;px<=right;px++) { bool match=Matches(px,row,pixels); if(match && !inSpan) spans.Push((px,row)); inSpan=match; }
            }
        }
        // Extend only one anti-aliased boundary pixel from the connected interior. Never flood
        // through a border: opaque foreign colours remain barriers, even at intersections.
        bool Fringe(uint pixel)
        {
            byte a=(byte)(pixel>>24);
            SKColor c=new(a==0?(byte)0:(byte)Math.Min(255,((pixel>>16)&255)*255/a),a==0?(byte)0:(byte)Math.Min(255,((pixel>>8)&255)*255/a),a==0?(byte)0:(byte)Math.Min(255,(pixel&255)*255/a),a);
            if(target.Alpha<255) return c.Alpha>0 && c.Alpha<255;
            if(c.Alpha!=255) return false;
            int a0=(int)((targetPixel>>16)&255),a1=(int)((targetPixel>>8)&255),a2=(int)(targetPixel&255);
            int b0=(int)((boundaryColor>>16)&255),b1=(int)((boundaryColor>>8)&255),b2=(int)(boundaryColor&255);
            int d0=b0-a0,d1=b1-a1,d2=b2-a2;
            int delta,value;
            if(Math.Abs(d0)>=Math.Abs(d1) && Math.Abs(d0)>=Math.Abs(d2)) { delta=d0; value=c.Red-a0; }
            else if(Math.Abs(d1)>=Math.Abs(d2)) { delta=d1; value=c.Green-a1; }
            else { delta=d2; value=c.Blue-a2; }
            if(delta==0) return false;
            double t=(double)value/delta;
            return t>0 && t<1 && Math.Abs(c.Red-(a0+t*d0))<=4 && Math.Abs(c.Green-(a1+t*d1))<=4 && Math.Abs(c.Blue-(a2+t*d2))<=4;
        }
        var expanded=new System.Collections.BitArray(visited);
        for(int py=0;py<height;py++) for(int px=0;px<width;px++)
        {
            int i=py*width+px;
            if(visited[i] || (clip is not null && !clip.Contains(px+.5f,py+.5f))) continue;
            bool adjacent=px>0 && visited[i-1] || px+1<width && visited[i+1] || py>0 && visited[i-width] || py+1<height && visited[i+width];
            if(adjacent && Fringe(pixels[py*stride+px] | (opaque?0xff000000u:0))) expanded[i]=true;
        }
        static uint Blend(uint top,uint bottom)
        {
            uint inverse=255-(top>>24);
            uint Channel(int shift)=>Math.Min(255,((top>>shift)&255)+(((bottom>>shift)&255)*inverse+127)/255);
            return Channel(24)<<24 | Channel(16)<<16 | Channel(8)<<8 | Channel(0);
        }
        var output=MemoryMarshal.Cast<byte,uint>(result.GetPixelSpan()); int outputStride=result.RowBytes/4;
        bool sameFormat=result.ColorType==input.ColorType && result.AlphaType!=SKAlphaType.Unpremul;
        for(int py=0;py<height;py++) for(int px=0;px<width;px++) if(expanded[py*width+px])
        {
            uint old=pixels[py*stride+px] | (opaque?0xff000000u:0);
            // Filling a transparent area goes under its partially covered outline.
            uint blended=target.Alpha<255 ? Blend(old,fillPixel) : Blend(fillPixel,old);
            if(sameFormat) output[py*outputStride+px]=blended;
            else
            {
                // Rare non-32-bit caller-owned input retains its original bitmap format.
                byte a=(byte)(blended>>24);
                byte C(int shift)=>(byte)(a==0?0:Math.Min(255,((blended>>shift)&255)*255/a));
                result.SetPixel(px,py,input.ColorType==SKColorType.Rgba8888?new SKColor(C(0),C(8),C(16),a):new SKColor(C(16),C(8),C(0),a));
            }
        }
        lock(sync) Install(result);
        result=null!; return true;
        }
        finally { result?.Dispose(); }
    }
}


