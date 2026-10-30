using SkiaSharp;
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
            try { using var canvas = new SKCanvas(next); using var image = SKImage.FromBitmap(bitmap); canvas.DrawImage(image, new SKRect(0,0,width,height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None)); }
            catch { next.Dispose(); throw; }
            Install(next);
        }
    }
    public void Transform(ImageTransform transform)
    {
        lock (sync)
        {
            bool quarter = transform is ImageTransform.RotateRight or ImageTransform.RotateLeft;
            int w = quarter ? Height : Width, h = quarter ? Width : Height;
            var next = CreateBitmap(w,h,SKColors.Transparent);
            try
            {
                using var canvas = new SKCanvas(next);
                switch (transform)
                {
                    case ImageTransform.RotateRight: canvas.Translate(w,0); canvas.RotateDegrees(90); break;
                    case ImageTransform.RotateLeft: canvas.Translate(0,h); canvas.RotateDegrees(-90); break;
                    case ImageTransform.Rotate180: canvas.Translate(w,h); canvas.RotateDegrees(180); break;
                    case ImageTransform.FlipHorizontal: canvas.Translate(w,0); canvas.Scale(-1,1); break;
                    case ImageTransform.FlipVertical: canvas.Translate(0,h); canvas.Scale(1,-1); break;
                }
                canvas.DrawBitmap(bitmap,0,0);
            }
            catch { next.Dispose(); throw; }
            Install(next);
        }
    }
    public SKBitmap Extract(SelectionRegion? selection)
    {
        lock (sync)
        {
            var bounds = selection?.Bounds(Width,Height) ?? new SKRectI(0,0,Width,Height);
            if (bounds.Width < 1 || bounds.Height < 1) throw new ArgumentException("Zaznaczenie jest puste.");
            var result = CreateBitmap(bounds.Width,bounds.Height,SKColors.Transparent);
            using var canvas = new SKCanvas(result); canvas.Translate(-bounds.Left,-bounds.Top);
            if (selection is not null) { using var clip = selection.CreatePath(); canvas.ClipPath(clip); }
            canvas.DrawBitmap(bitmap,0,0); return result;
        }
    }
    public void Delete(SelectionRegion? selection)
    {
        Edit(canvas => { using var paint = new SKPaint { BlendMode = SKBlendMode.Src, Color=EraseColor }; if (selection is null) canvas.DrawRect(0,0,Width,Height,paint); else { using var path = selection.CreatePath(); canvas.DrawPath(path,paint); } },false);
    }
    public void MoveSelection(SelectionRegion selection, int dx, int dy)
    {
        lock (sync)
        {
            using var part = Extract(selection); var b = selection.Bounds(Width,Height);
            Edit(canvas => { using var paint = new SKPaint { BlendMode = SKBlendMode.Src, Color=EraseColor }; using var path = selection.CreatePath(); canvas.DrawPath(path,paint); canvas.DrawBitmap(part,b.Left+dx,b.Top+dy); },false);
        }
    }
    private SKBitmap? movingPixels;
    private SelectionRegion? movingRegion;
    private SKRectI movingBounds;
    private int moveX,moveY;
    public void BeginMovePreview(SelectionRegion region)
    {
        lock(sync) { ClearMovePreview(); movingPixels=Extract(region); movingRegion=region; movingBounds=region.Bounds(Width,Height); moveX=moveY=0; }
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
    public void Crop(SelectionRegion selection) { lock(sync) Install(Extract(selection)); }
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
        var visited=new System.Collections.BitArray(width*height);
        var spans=new Stack<(int X,int Y)>(); spans.Push((x,y));
        using var clip=region?.CreatePath();
        bool Matches(int px,int py)
        {
            if(visited[py*width+px] || (clip is not null && !clip.Contains(px+.5f,py+.5f))) return false;
            var c=source.GetPixel(px,py);
            int P(byte v,byte a)=>v*a/255;
            return Math.Max(Math.Max(Math.Abs(P(c.Red,c.Alpha)-P(target.Red,target.Alpha)),Math.Abs(P(c.Green,c.Alpha)-P(target.Green,target.Alpha))),Math.Max(Math.Abs(P(c.Blue,c.Alpha)-P(target.Blue,target.Alpha)),Math.Abs(c.Alpha-target.Alpha)))<=tolerance;
        }
        while(spans.TryPop(out var seed))
        {
            if(!Matches(seed.X,seed.Y)) continue;
            int left=seed.X,right=seed.X;
            while(left>0 && Matches(left-1,seed.Y)) left--;
            while(right+1<width && Matches(right+1,seed.Y)) right++;
            for(int px=left;px<=right;px++) { visited[seed.Y*width+px]=true; }
            for(int side=-1;side<=1;side+=2)
            {
                int row=seed.Y+side;
                if(row<0 || row>=height) continue;
                bool inSpan=false;
                for(int px=left;px<=right;px++) { bool match=Matches(px,row); if(match && !inSpan) spans.Push((px,row)); inSpan=match; }
            }
        }
        // Extend only one anti-aliased boundary pixel from the connected interior. Never flood
        // through a border: opaque foreign colours remain barriers, even at intersections.
        bool Fringe(SKColor c)
        {
            if(target.Alpha<255) return c.Alpha>0 && c.Alpha<255;
            if(c.Alpha!=255) return false;
            int[] a=[target.Red,target.Green,target.Blue], b=[color.Red,color.Green,color.Blue], v=[c.Red,c.Green,c.Blue];
            int axis=Enumerable.Range(0,3).MaxBy(i=>Math.Abs(b[i]-a[i]));
            if(b[axis]==a[axis]) return false;
            double t=(double)(v[axis]-a[axis])/(b[axis]-a[axis]);
            return t>0 && t<1 && Enumerable.Range(0,3).All(i=>Math.Abs(v[i]-(a[i]+t*(b[i]-a[i])))<=4);
        }
        var expanded=new System.Collections.BitArray(visited);
        for(int py=0;py<height;py++) for(int px=0;px<width;px++)
        {
            int i=py*width+px;
            if(visited[i] || (clip is not null && !clip.Contains(px+.5f,py+.5f))) continue;
            bool adjacent=px>0 && visited[i-1] || px+1<width && visited[i+1] || py>0 && visited[i-width] || py+1<height && visited[i+width];
            if(adjacent && Fringe(source.GetPixel(px,py))) expanded[i]=true;
        }
        SKColor Blend(SKColor top,SKColor bottom)
        {
            double a=top.Alpha/255d,b=bottom.Alpha/255d,alpha=a+b*(1-a);
            if(alpha==0) return SKColors.Transparent;
            byte Channel(byte t,byte u)=>(byte)Math.Clamp(Math.Round((t*a+u*b*(1-a))/alpha),0,255);
            return new(Channel(top.Red,bottom.Red),Channel(top.Green,bottom.Green),Channel(top.Blue,bottom.Blue),(byte)Math.Round(alpha*255));
        }
        for(int py=0;py<height;py++) for(int px=0;px<width;px++) if(expanded[py*width+px])
        {
            var old=source.GetPixel(px,py); var fill=color.WithAlpha(opacity);
            // Filling a transparent area goes under its partially covered outline.
            result.SetPixel(px,py,target.Alpha<255 ? Blend(old,fill) : Blend(fill,old));
        }
        lock(sync) Install(result);
        result=null!; return true;
        }
        finally { result?.Dispose(); }
    }
}


