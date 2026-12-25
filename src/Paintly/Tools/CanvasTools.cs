using Paintly.Drawing;
using Paintly.Brushes;
using SkiaSharp;
namespace Paintly.Tools;
public enum ShapeKind { Line, Curve, Rectangle, RoundedRectangle, Ellipse, Triangle, Arrow, Polygon, Heart, Star, Diamond, Pentagon, Hexagon, Trapezoid, Lightning, SpeechBubble, Plus }
public sealed record ToolOptions(SKColor Color, float Size, byte Opacity, ShapeKind Shape, bool Fill, int Tolerance, string Text, string FontFamily, float FontSize, bool Bold, bool Italic, float Stabilization = 0, bool UsePenPressure = true, float MaxVisualLag = float.PositiveInfinity, string? Special = null, bool AlphaMove = false, bool Contiguous = true, SKColor? TransparentKey = null);
public sealed class ToolContext(RasterDocument document, ToolOptions options, SelectionRegion? selection,
    Action<SelectionRegion?> select, Action<SKColor> pick, Action<Action> execute, Action changed, Action<SKColor>? pickSecondary = null)
{
    public RasterDocument Document { get; } = document;
    public ToolOptions Options { get; } = options;
    public SelectionRegion? Selection { get; } = selection;
    public Action<SelectionRegion?> Select { get; } = select;
    public Action<SKColor> Pick { get; } = pick;
    public Action<SKColor> PickSecondary { get; } = pickSecondary ?? pick;
    public Action<Action> Execute { get; } = execute;
    public Action Changed { get; } = changed;
    public float Pressure { get; set; } = 1;
    /// <summary>Right mouse button / secondary colour is active for this gesture.</summary>
    public bool Secondary { get; set; }
    /// <summary>Shift: add to the current selection instead of replacing it.</summary>
    public bool SelectionAdd { get; set; }
    /// <summary>Ctrl: subtract from the current selection.</summary>
    public bool SelectionSubtract { get; set; }
}
public interface ITool
{
    void Begin(ToolContext context, SKPoint point);
    void Move(ToolContext context, SKPoint point);
    void End(ToolContext context, SKPoint point);
    void Cancel(ToolContext context);
}
public abstract class CanvasTool : ITool
{
    public abstract void Begin(ToolContext c, SKPoint p);
    public virtual void Move(ToolContext c, SKPoint p) { }
    public virtual void End(ToolContext c, SKPoint p) { }
    public virtual void Cancel(ToolContext c) => c.Document.Cancel();
}
public class BrushTool : CanvasTool
{
    protected virtual bool Erase => false;
    protected virtual BrushKind Kind => BrushKind.Round;
    protected virtual float Size(ToolOptions o) => o.Size;
    public override void Begin(ToolContext c, SKPoint p) => c.Document.BeginBrush(p,Kind,Size(c.Options),c.Options.Color,c.Options.Opacity,c.Options.Stabilization,Erase,pressure:c.Options.UsePenPressure?c.Pressure:1,maxLag:c.Options.MaxVisualLag,special:c.Options.Special);
    public override void Move(ToolContext c, SKPoint p) => c.Document.Move(p,c.Options.UsePenPressure?c.Pressure:1);
    public override void End(ToolContext c, SKPoint p) { c.Document.FinishBrush(p); c.Execute(() => c.Document.Commit()); }
}
public sealed class EraserTool : BrushTool { protected override bool Erase => true; }
public sealed class PencilTool : BrushTool { protected override BrushKind Kind => BrushKind.Pencil; }
public sealed class ArtisticBrushTool(BrushKind kind) : BrushTool { protected override BrushKind Kind => kind; }
public sealed class BucketTool : CanvasTool
{
    public override void Begin(ToolContext c, SKPoint p) => c.Execute(() => c.Document.FloodFill((int)p.X,(int)p.Y,c.Options.Color,c.Options.Opacity,c.Options.Tolerance));
}
public sealed class PickerTool : CanvasTool
{
    public override void Begin(ToolContext c, SKPoint p)
    {
        var sampled = c.Document.Sample((int)p.X,(int)p.Y);
        if (c.Secondary) c.PickSecondary(sampled); else c.Pick(sampled);
    }
}
public sealed class MagicWandTool : CanvasTool
{
    public override void Begin(ToolContext c, SKPoint p)
    {
        int width = c.Document.Width, height = c.Document.Height;
        var mask = c.Document.MagicWandMask((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y), c.Options.Tolerance, c.Options.Contiguous);
        if (c.SelectionSubtract && !c.SelectionAdd)
        {
            if (c.Selection is not null) c.Select(SelectionRegion.CombineMask(c.Selection, mask, width, height, subtract: true));
        }
        else if (c.SelectionAdd)
            c.Select(SelectionRegion.CombineMask(c.Selection, mask, width, height, subtract: false));
        else
            c.Select(SelectionRegion.CombineMask(null, mask, width, height, subtract: false));
    }
}
public static class TextPainter
{
    public static void Draw(SKCanvas canvas,ToolOptions o,SKPoint p)
    {
        if(string.IsNullOrWhiteSpace(o.Text)) return;
        using var face=SKTypeface.FromFamilyName(o.FontFamily,o.Bold?SKFontStyleWeight.Bold:SKFontStyleWeight.Normal,SKFontStyleWidth.Normal,o.Italic?SKFontStyleSlant.Italic:SKFontStyleSlant.Upright);
        using var font=new SKFont(face,o.FontSize);
        using var paint=new SKPaint { IsAntialias=true,Color=o.Color.WithAlpha(o.Opacity) };
        float y=p.Y;
        foreach(var line in o.Text.Replace("\r","").Split('\n')) { canvas.DrawText(line,p.X,y,SKTextAlign.Left,font,paint); y+=o.FontSize*1.25f; }
    }
    /// <summary>Preview bounds of the text block (document coordinates); used only for the temporary field frame.</summary>
    public static SKRect Measure(ToolOptions o, SKPoint p)
    {
        if(string.IsNullOrWhiteSpace(o.Text)) return SKRect.Empty;
        using var face=SKTypeface.FromFamilyName(o.FontFamily,o.Bold?SKFontStyleWeight.Bold:SKFontStyleWeight.Normal,SKFontStyleWidth.Normal,o.Italic?SKFontStyleSlant.Italic:SKFontStyleSlant.Upright);
        using var font=new SKFont(face,o.FontSize);
        float width=0, y=p.Y; int lines=0;
        foreach(var line in o.Text.Replace("\r","").Split('\n')) { width=MathF.Max(width,font.MeasureText(line)); y+=o.FontSize*1.25f; lines++; }
        float height=MathF.Max(o.FontSize,(lines-1)*o.FontSize*1.25f+o.FontSize);
        return new SKRect(p.X, p.Y-o.FontSize*.82f, p.X+width, p.Y-o.FontSize*.82f+height);
    }
}
public sealed class TextTool : CanvasTool
{
    public override void Begin(ToolContext c,SKPoint p)
    {
        if(!string.IsNullOrWhiteSpace(c.Options.Text)) c.Execute(()=>c.Document.Edit(canvas=>TextPainter.Draw(canvas,c.Options,p)));
    }
}
/// <summary>Canvas-side behaviour lives in the text overlay; pressing the canvas with this tool never paints pixels.</summary>
public sealed class CursorTool : CanvasTool
{
    public override void Begin(ToolContext c,SKPoint p) { }
}public sealed class ShapeTool : CanvasTool
{
    private SKPoint start;
    public override void Begin(ToolContext c, SKPoint p) { start=p; Move(c,p); }
    public override void Move(ToolContext c, SKPoint p) => c.Document.Preview(canvas => ShapePainter.Draw(canvas,c.Options,start,p),c.Options.Opacity);
    public override void End(ToolContext c, SKPoint p) { Move(c,p); c.Execute(() => c.Document.Commit()); }
}
public static class ShapePainter
{
    public static void Draw(SKCanvas canvas, ToolOptions o, SKPoint start, SKPoint end)
    {
        using var path = new SKPath(); var rect = new SKRect(Math.Min(start.X,end.X),Math.Min(start.Y,end.Y),Math.Max(start.X,end.X),Math.Max(start.Y,end.Y));
        switch(o.Shape)
        {
            case ShapeKind.Line: path.MoveTo(start); path.LineTo(end); break;
            case ShapeKind.Curve: path.MoveTo(start); path.QuadTo(new SKPoint((start.X+end.X)/2,Math.Min(start.Y,end.Y)-Math.Abs(end.X-start.X)*.3f),end); break;
            case ShapeKind.Rectangle: path.AddRect(rect); break;
            case ShapeKind.RoundedRectangle: path.AddRoundRect(rect,Math.Min(20,rect.Width/4),Math.Min(20,rect.Height/4)); break;
            case ShapeKind.Ellipse: path.AddOval(rect); break;
            case ShapeKind.Triangle: path.AddPoly([new(rect.MidX,rect.Top),new(rect.Right,rect.Bottom),new(rect.Left,rect.Bottom)],true); break;
            case ShapeKind.Arrow:
                path.MoveTo(start); path.LineTo(end);
                float angle=MathF.Atan2(end.Y-start.Y,end.X-start.X), len=Math.Max(16,o.Size*3);
                path.MoveTo(new(end.X-len*MathF.Cos(angle-.5f),end.Y-len*MathF.Sin(angle-.5f))); path.LineTo(end); path.LineTo(new(end.X-len*MathF.Cos(angle+.5f),end.Y-len*MathF.Sin(angle+.5f))); break;
            case ShapeKind.Heart:
            case ShapeKind.Star:
            case ShapeKind.Diamond:
            case ShapeKind.Pentagon:
            case ShapeKind.Hexagon:
            case ShapeKind.Trapezoid:
            case ShapeKind.Lightning:
            case ShapeKind.SpeechBubble:
            case ShapeKind.Plus:
                using(var geometry=SKPath.ParseSvgPathData(ShapeCatalog.Items[(int)o.Shape].IconPath))
                {
                    geometry.Transform(SKMatrix.CreateScale(rect.Width/24,rect.Height/24)); geometry.Offset(rect.Left,rect.Top); path.AddPath(geometry);
                }
                break;
            case ShapeKind.Polygon:
                throw new InvalidOperationException("Wielokąt wymaga punktów.");
        }
        DrawPath(canvas,o,path);
    }
    public static void DrawPath(SKCanvas canvas,ToolOptions o,SKPath path)
    {
        using var paint = new SKPaint { IsAntialias=true, Color=o.Color, StrokeWidth=o.Size, StrokeCap=SKStrokeCap.Round, StrokeJoin=SKStrokeJoin.Round };
        if(o.Fill && o.Shape is not (ShapeKind.Line or ShapeKind.Curve or ShapeKind.Arrow)) { paint.Style=SKPaintStyle.Fill; canvas.DrawPath(path,paint); }
        paint.Style=SKPaintStyle.Stroke; canvas.DrawPath(path,paint);
    }
}
public class RectangleSelectTool : CanvasTool
{
    protected SKPoint start;
    public override void Begin(ToolContext c, SKPoint p) { start=p; c.Select(null); }
    public override void Move(ToolContext c, SKPoint p) => c.Select(SelectionRegion.Rectangle(start,p));
    public override void End(ToolContext c, SKPoint p) => Move(c,p);
    public override void Cancel(ToolContext c) => c.Select(null);
}
public sealed class LassoSelectTool : CanvasTool
{
    private readonly List<SKPoint> points = new();
    public override void Begin(ToolContext c, SKPoint p) { points.Clear(); points.Add(p); c.Select(null); }
    public override void Move(ToolContext c, SKPoint p) { if (points.Count<2 || SKPoint.Distance(points[^1],p)>1) points.Add(p); c.Select(new SelectionRegion(points)); }
    public override void End(ToolContext c, SKPoint p) { Move(c,p); if(points.Count<3) c.Select(null); }
    public override void Cancel(ToolContext c) => c.Select(null);
}
public sealed class CropTool : RectangleSelectTool { } // The explicit Crop command confirms the selected area.
public sealed class MoveSelectionTool : CanvasTool
{
    private SKPoint start; private bool valid;
    public override void Begin(ToolContext c, SKPoint p) { start=p; valid=c.Selection?.Contains(p)==true; if(valid) c.Document.BeginMovePreview(c.Selection!,c.Options.AlphaMove,c.Options.TransparentKey); }
    public override void Move(ToolContext c, SKPoint p) { if(valid) { c.Document.UpdateMovePreview((int)(p.X-start.X),(int)(p.Y-start.Y)); c.Select(c.Selection!.Offset((int)(p.X-start.X),(int)(p.Y-start.Y))); } }
    public override void End(ToolContext c, SKPoint p)
    {
        if(!valid) return;
        int dx=(int)(p.X-start.X),dy=(int)(p.Y-start.Y);
        c.Execute(() => { c.Document.MoveSelection(c.Selection!,dx,dy,c.Options.AlphaMove,c.Options.TransparentKey); });
        c.Select(c.Selection!.Offset(dx,dy));
    }
    public override void Cancel(ToolContext c) { c.Document.Cancel(); c.Select(c.Selection); }
}
// Multi-click polygon: click vertices, then Enter or double-click to commit. Escape cancels.
public sealed class PolygonTool : CanvasTool
{
    private readonly List<SKPoint> points = new();
    public bool Pending => points.Count>0;
    public override void Begin(ToolContext c, SKPoint p) { points.Add(p); Move(c,p); }
    public override void Move(ToolContext c, SKPoint p) => c.Document.Preview(canvas =>
    {
        using var path=new SKPath(); path.AddPoly(points.Append(p).ToArray(),true); ShapePainter.DrawPath(canvas,c.Options,path);
    },c.Options.Opacity);
    public void Complete(ToolContext c)
    {
        if(points.Count<3) { Cancel(c); return; }
        c.Document.Preview(canvas => { using var path=new SKPath(); path.AddPoly(points.ToArray(),true); ShapePainter.DrawPath(canvas,c.Options,path); },c.Options.Opacity);
        c.Execute(() => c.Document.Commit()); points.Clear();
    }
    public override void Cancel(ToolContext c) { points.Clear(); base.Cancel(c); }
}
// Quadratic curve: drag endpoints, then drag/click the control point and release.
public sealed class CurveTool : CanvasTool
{
    private SKPoint a,b; private bool control;
    public bool Pending => control;
    public override void Begin(ToolContext c,SKPoint p) { if(!control) a=b=p; else Move(c,p); }
    public override void Move(ToolContext c,SKPoint p)
    {
        if(!control) b=p;
        var mid=control?p:new SKPoint((a.X+b.X)/2,(a.Y+b.Y)/2);
        c.Document.Preview(canvas => { using var path=new SKPath(); path.MoveTo(a); path.QuadTo(mid,b); ShapePainter.DrawPath(canvas,c.Options,path); },c.Options.Opacity);
    }
    public override void End(ToolContext c,SKPoint p) { Move(c,p); if(control) { c.Execute(() => c.Document.Commit()); control=false; } else control=true; }
    public override void Cancel(ToolContext c) { control=false; base.Cancel(c); }
}
public static class ToolFactory
{
    public static ITool Create(string name,ShapeKind shape,bool lasso) => name switch
    {
        "Pisak" => new ClassicBrush(), "Ołówek" => new PencilTool(), "Gumka" => new EraserTool(),
        "Kursor" => new CursorTool(), "Wiadro" => new BucketTool(), "Pipeta" => new PickerTool(), "Tekst" => new TextTool(),
        "Figury" when shape==ShapeKind.Polygon => new PolygonTool(), "Figury" when shape==ShapeKind.Curve => new CurveTool(), "Figury" => new ShapeTool(),
        "Zaznaczanie" when lasso => new LassoSelectTool(), "Zaznaczanie" => new RectangleSelectTool(),
        "Kadrowanie" => new CropTool(), "Przesuwanie" => new MoveSelectionTool(), "Różdżka" => new MagicWandTool(),
        _ when BrushCatalog.Find(name) is { } preset => new ArtisticBrushTool(preset.Kind),
        _ => throw new NotSupportedException(name)
    };
}



