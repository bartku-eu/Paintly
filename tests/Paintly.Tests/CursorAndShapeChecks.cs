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
            if(name=="Ołówek") Check(hotspot==new SKPointI(3,29),"pencil graphite is the hotspot");
            if(name=="Wiadro") Check(hotspot==new SKPointI(30,32),"bucket droplet is the hotspot");
            Check(image.GetPixel(5,5).Alpha==0 || name is "Tekst" or "Zaznaczanie" or "Figury" or "Kadrowanie" or "Wiadro","cursor has no former crosshair: "+name);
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
