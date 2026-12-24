using Paintly.Models;
using Paintly.Tools;
using Paintly.Views;
using SkiaSharp;
static class CursorAndShapeChecks
{
    static void Check(bool ok,string name) { if(!ok) throw new Exception(name); Console.WriteLine("PASS "+name); }
    public static void Run()
    {
        foreach(string name in new[]{"Pisak","Ołówek","Pióro wieczne","Zakreślacz","Aerograf","Kredka","Pastel","Węgiel","Pędzel olejny","Akwarela","Kaligrafia","Wiadro","Pipeta","Gumka","Tekst","Figury","Zaznaczanie","Kadrowanie","Przesuwanie"})
        {
            using var image=CursorArtwork.Render(new ToolDescriptor(name,"M3,3 L20,20","test"),out var hotspot);
            Check(hotspot.X>=0 && hotspot.Y>=0 && hotspot.X<image.Width && hotspot.Y<image.Height && image.GetPixel(hotspot.X,hotspot.Y).Alpha>0,"cursor action point lies on artwork: "+name);
            Check(Enumerable.Range(0,40).Any(x => Enumerable.Range(0,40).Any(y => image.GetPixel(x,y).Alpha > 200)),
                "cursor renders visible artwork: "+name);
        }
        var overlayBounds = new Avalonia.Rect(0, 0, 1920, 1280);
        var pitch = new ToolOptions(SKColors.Blue, 24, 255, ShapeKind.Rectangle, false, 32, "", "Segoe UI", 20, false, false);
        var ring = ToolCursorOverlay.Compute(overlayBounds, 1920, 1280, new SKPoint(400, 300), pitch, "Pisak");
        Check(ring.Shape == ToolCursorShape.BrushRing && Math.Abs(ring.Radius - 12f) < .01f && ring.IconRect.Left > ring.Center.X + ring.Radius,
            "brush cursor ring matches tool thickness and icon sits bottom-right outside the ring");
        var pencil = ToolCursorOverlay.Compute(overlayBounds, 1920, 1280, new SKPoint(10, 10), pitch with { Size = 40 }, "Ołówek");
        Check(Math.Abs(pencil.EffectiveSize - 8f) < .01f && Math.Abs(pencil.Radius - 4f) < .01f, "pencil cursor honours its 8 px limit");
        var zoomed = ToolCursorOverlay.Compute(new Avalonia.Rect(0, 0, 672, 448), 1920, 1280, new SKPoint(400, 300), pitch, "Pisak");
        Check(Math.Abs(zoomed.Radius - 4.2f) < .05f, "brush cursor ring scales with view zoom");
        var tiny = ToolCursorOverlay.Compute(new Avalonia.Rect(0, 0, 192, 128), 1920, 1280, new SKPoint(10, 10), pitch with { Size = 4 }, "Pisak");
        Check(tiny.Radius >= 3f, "tiny brush ring keeps a visible minimum radius");
        var bucket = ToolCursorOverlay.Compute(overlayBounds, 1920, 1280, new SKPoint(50, 60), pitch, "Wiadro");
        Check(bucket.Shape == ToolCursorShape.Crosshair && bucket.IconRect.Left > bucket.Center.X + 8, "non-brush tools use a crosshair with the tool icon bottom-right");
        var textOptions = pitch with { Text = "Przykładowy tekst", FontFamily = "Segoe UI", FontSize = 24 };
        var textCursor = ToolCursorOverlay.Compute(overlayBounds, 1920, 1280, new SKPoint(100, 100), textOptions, "Tekst");
        Check(textCursor.Shape == ToolCursorShape.None && textCursor.IconRect.IsEmpty, "text tool has no crosshair or tool icon");
        using (var textOverlay = new SKBitmap(80, 60))
        {
            using (var canvas = new SKCanvas(textOverlay)) { canvas.Clear(SKColors.Transparent); ToolCursorOverlay.Draw(canvas, textCursor, null); }
            Check(textOverlay.Pixels.All(p => p.Alpha == 0), "text tool overlay draws nothing (only the text preview and field frame are shown)");
        }
        var measured = TextPainter.Measure(textOptions, new SKPoint(20, 40));
        Check(measured.Width > 40 && measured.Height >= 20, "text preview measurement provides a field frame around the sample text");
        using (var overlay = new SKBitmap(120, 100))
        {
            using (var canvas = new SKCanvas(overlay))
            {
                canvas.Clear(new SKColor(40, 80, 120));
                ToolCursorOverlay.Draw(canvas, ring, null);
            }
            Check(overlay.GetPixel(40, 18).Alpha > 0 && overlay.GetPixel(40, 20).Alpha == 255, "overlay paints the ring outline and exact centre dot");
            using var cross = new SKBitmap(120, 100);
            using (var canvas = new SKCanvas(cross))
            {
                canvas.Clear(new SKColor(40, 80, 120));
                ToolCursorOverlay.Draw(canvas, bucket with { Center = new SKPoint(40, 40), IconRect = new SKRect(52, 52, 68, 68) }, "M3,3 L20,20");
            }
            Check(cross.GetPixel(40, 40).Alpha == 255 && cross.GetPixel(40, 34).Alpha > 0, "overlay paints the crosshair and centre dot");
        }
        Check(ShapeCatalog.Items.Count==Enum.GetValues<ShapeKind>().Length,"shape picker and renderer catalogue stay aligned");
        for(int i=0;i<ShapeCatalog.Items.Count;i++) Check((int)ShapeCatalog.Items[i].Kind==i,"shape catalogue index "+i);
        foreach(var shape in ShapeCatalog.Items.Skip(8))
        {
            foreach(bool filled in new[]{false,true})
            {
                using var d=new Paintly.Drawing.RasterDocument(160,120,SKColors.Transparent);
                var options=new ToolOptions(SKColors.Red,2,255,shape.Kind,filled,32,"","Segoe UI",20,false,false);
                d.Preview(canvas=>ShapePainter.Draw(canvas,options,new(120,90),new(25,20)));
                using(var snapshot=d.Snapshot()) Check(!snapshot.Bytes.Any(b=>b!=0),"new shape preview leaves image untouched: "+shape.Name);
                d.Commit(); using var image=d.Snapshot();
                Check(image.Bytes.Any(b=>b!=0),"new shape renders "+(filled?"fill: ":"outline: ")+shape.Name);
                Check(image.GetPixel(0,0).Alpha==0 && image.GetPixel(159,119).Alpha==0,"new shape respects drag bounds: "+shape.Name);
                d.Undo(); using var undone=d.Snapshot(); Check(!undone.Bytes.Any(b=>b!=0),"new shape undo: "+shape.Name);
            }
        }
    }
}
