using SkiaSharp;
using System.Runtime.InteropServices;
namespace Paintly.Drawing;
public sealed class SelectionRegion
{
    private readonly SKPoint[] points;
    public SelectionRegion(IEnumerable<SKPoint> points) => this.points = points.ToArray();
    public static SelectionRegion Rectangle(SKPoint a, SKPoint b) => new([new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y)), new(Math.Max(a.X,b.X),Math.Min(a.Y,b.Y)), new(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)), new(Math.Min(a.X,b.X),Math.Max(a.Y,b.Y))]);
    public SKPath CreatePath() { var path = new SKPath(); path.AddPoly(points, true); return path; }
    public SelectionRegion Offset(float x, float y) => new(points.Select(p => new SKPoint(p.X + x, p.Y + y)));
    public SKRectI Bounds(int width, int height)
    {
        using var path = CreatePath(); var b = path.Bounds;
        return new(Math.Clamp((int)Math.Floor(b.Left),0,width),Math.Clamp((int)Math.Floor(b.Top),0,height),Math.Clamp((int)Math.Ceiling(b.Right),0,width),Math.Clamp((int)Math.Ceiling(b.Bottom),0,height));
    }
    public bool Contains(SKPoint point) { using var path = CreatePath(); return path.Contains(point.X, point.Y); }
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
    public void MoveSelection(SelectionRegion selection, int dx, int dy, bool alphaOnly = false)
    {
        lock (sync)
        {
            using var part = alphaOnly ? ExtractContent(selection) : Extract(selection); var b = selection.Bounds(Width,Height);
            Edit(canvas => { using var paint = new SKPaint { BlendMode = SKBlendMode.Src, Color=EraseColor }; using var path = selection.CreatePath(); canvas.DrawPath(path,paint); canvas.DrawBitmap(part,b.Left+dx,b.Top+dy); },false);
        }
    }
    private SKBitmap? movingPixels;
    private SelectionRegion? movingRegion;
    private SKRectI movingBounds;
    private int moveX,moveY;
    public void BeginMovePreview(SelectionRegion region, bool alphaOnly = false)
    {
        lock(sync) { ClearMovePreview(); movingPixels=alphaOnly ? ExtractContent(region) : Extract(region); movingRegion=region; movingBounds=region.Bounds(Width,Height); moveX=moveY=0; }
    }
    /// <summary>Extracts only visible content: transparent pixels (or the opaque background colour) are excluded so moving does not drag the background.</summary>
    private SKBitmap ExtractContent(SelectionRegion selection)
    {
        var b = selection.Bounds(Width,Height);
        var part = Extract(selection);
        bool keyOpaque = EraseColor.Alpha == 255;
        var erase = EraseColor;
        for (int y = 0; y < part.Height; y++) for (int x = 0; x < part.Width; x++)
        {
            var c = part.GetPixel(x,y);
            if (c.Alpha == 0 || keyOpaque && c.Red == erase.Red && c.Green == erase.Green && c.Blue == erase.Blue && c.Alpha == erase.Alpha)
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
        using var erase=new SKPaint { Color=EraseColor,BlendMode=SKBlendMode.Src };
        canvas.DrawPath(path,erase); canvas.DrawBitmap(movingPixels,movingBounds.Left+moveX,movingBounds.Top+moveY);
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


