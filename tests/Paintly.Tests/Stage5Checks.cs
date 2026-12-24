using Avalonia;
using Paintly.Brushes;
using Paintly.Drawing;
using Paintly.Input;
using SkiaSharp;

static class Stage5Checks
{
    static void Check(bool ok, string label) { if(!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    public static void Run()
    {
        Check(PointerPolicy.Pressure(.1f,false,true)==1 && PointerPolicy.Pressure(.1f,true,false)==1,"mouse and disabled pressure retain full brush size");
        Check(PointerPolicy.Pressure(float.NaN,true,true)==1 && PointerPolicy.Pressure(0,true,true,.4f)==.4f,
            "missing pen pressure preserves a safe previous value");
        Check(PointerPolicy.Pressure(2,true,true)==1,"pen pressure is bounded");
        var policy=new PointerPolicy();
        Check(!policy.SuppressTouch(0,true),"touch is allowed before any pen input");
        policy.PenSeen(100,true);
        Check(policy.SuppressTouch(5000,false),"active pen suppresses touch even without palm heuristics");
        policy.ReleasePen(5000);
        Check(PointerPolicy.PenQuietMilliseconds <= 400,"pen quiet period is short enough for responsive touch");
        Check(policy.SuppressTouch(5000 + PointerPolicy.PenQuietMilliseconds - 10,true) && !policy.SuppressTouch(5000 + PointerPolicy.PenQuietMilliseconds + 1,true),"pen guard expires after a short quiet period");
        Check(policy.SuppressTouch(6000,true,45,15) && !policy.SuppressTouch(6000,false,45,15),"large touch rejection is optional");

        foreach(var kind in Enum.GetValues<BrushKind>())
        {
            using var low=Stroke(kind,.08f); using var high=Stroke(kind,1);
            using var a=low.Snapshot(); using var b=high.Snapshot();
            int Area(SKBitmap image)=>image.Pixels.Count(p=>p.Alpha>3);
            Check(Area(b)>Area(a)*1.4,$"pen pressure changes brush footprint: {kind}");
            Check(low.Undo() && !low.CanUndo,$"pressure stroke is a single undo operation: {kind}");
        }
        using(var d=new RasterDocument(300,100,SKColors.Transparent))
        {
            d.BeginBrush(new(20,50),BrushKind.Round,32,SKColors.Blue,180,pressure:.05f);
            d.Move(new(270,50),1); d.FinishBrush(new(270,50)); d.Commit();
            int Width(int x)=>Enumerable.Range(0,100).Count(y=>d.Sample(x,y).Alpha>80);
            Check(Width(230)>Width(50)*1.5,"pressure interpolates smoothly along a sparse segment");
            Check(d.Sample(269,50).Alpha==180,"pen release preserves the last contact instead of forcing full/zero pressure");
        }
        var nav=new ViewportNavigation();
        nav.Begin(new(200,150),100,50,new(20,30));
        Check(nav.DocumentAnchor==new Point(360,240) && nav.Zoom(200)==100,"pinch retains an anchor in document pixels");
        var offset=nav.OffsetDelta(new(20,30),new(240,180),100);
        Check(offset==new Vector(140,90),"pan and pinch combine around the same anchor");
        Check(nav.Zoom(1000)==150 && nav.Zoom(1)==10,"pinch obeys zoom limits");
        nav.Begin(new(200,150),0,70,new(20,30));
        Check(nav.Zoom(100)==70 && nav.OffsetDelta(new(20,30),new(250,180),70)==new Vector(-50,-30),"one-finger navigation pans without changing zoom");
        nav.Begin(new(100,100),3,50,new(0,0));
        Check(nav.Zoom(100)==50,"near-coincident touches do not cause a zoom jump");
    }
    static RasterDocument Stroke(BrushKind kind,float pressure)
    {
        var d=new RasterDocument(240,120,SKColors.Transparent);
        d.BeginBrush(new(35,60),kind,40,SKColors.Blue,200,seed:42,pressure:pressure);
        d.Move(new(200,60),pressure); d.FinishBrush(new(200,60)); d.Commit(); return d;
    }
}
