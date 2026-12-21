using Paintly.Brushes;
using Paintly.Drawing;
using Paintly.ViewModels;
using SkiaSharp;

static class Stage6Checks
{
    static void Check(bool ok,string label) { if(!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    public static void Run()
    {
        foreach(var type in new[]{SKColorType.Bgra8888,SKColorType.Rgba8888,SKColorType.Rgb565,SKColorType.Alpha8})
        foreach(var alpha in new[]{SKAlphaType.Premul,SKAlphaType.Unpremul,SKAlphaType.Opaque})
        {
            if(type==SKColorType.Rgb565 && alpha!=SKAlphaType.Opaque || type==SKColorType.Alpha8 && alpha!=SKAlphaType.Premul) continue;
            var b=new SKBitmap(64,40,type,alpha);
            b.Erase(new SKColor(30,70,120,alpha==SKAlphaType.Opaque?(byte)255:(byte)96));
            using(var c=new SKCanvas(b)) using(var p=new SKPaint { Color=SKColors.Black }) c.DrawRect(31,0,1,40,p);
            using var expected=b.Copy();
            using(var c=new SKCanvas(expected)) using(var p=new SKPaint { Color=new SKColor(210,35,80,128),BlendMode=alpha==SKAlphaType.Opaque?SKBlendMode.SrcOver:SKBlendMode.DstOver }) c.DrawRect(0,0,31,40,p);
            using var d=new RasterDocument(b);
            Check(d.FloodFill(3,5,new SKColor(210,35,80),128,0),$"fast fill supports {type}/{alpha}");
            using var actual=d.Snapshot();
            var a=actual.GetPixel(10,10); var e=expected.GetPixel(10,10);
            int tolerance=type==SKColorType.Rgb565?9:3;
            Check(Math.Abs(a.Red-e.Red)<=tolerance && Math.Abs(a.Green-e.Green)<=tolerance && Math.Abs(a.Blue-e.Blue)<=tolerance && Math.Abs(a.Alpha-e.Alpha)<=1,
                $"fast fill matches native premultiplied composition: {type}/{alpha}");
            Check(actual.GetPixel(45,10)==expected.GetPixel(45,10),"fill does not cross solid boundary");
            d.Undo(); Check(d.Sample(10,10)==b.GetPixel(10,10),"optimized fill retains exact undo pixels");
        }
        using(var d=new RasterDocument(CreatePadded()))
        {
            Check(d.EraseColor==SKColors.White,"alpha scan ignores transparent row padding");
            d.FloodFill(0,0,SKColors.Red,255,0);
            bool filled=true; for(int y=0;y<9;y++) for(int x=0;x<17;x++) filled&=d.Sample(x,y)==SKColors.Red;
            Check(filled,"fast fill respects padded bitmap row stride");
        }
        using(var vm=new MainViewModel(new FakeDialogs()))
        {
            vm.ColorHex="#A14F22"; Check(vm.IsColorHexValid && vm.ActiveColor==new SKColor(161,79,34),"custom HEX selects an exact RGB colour");
            vm.ColorHex="#12"; Check(!vm.IsColorHexValid && vm.ActiveColor==new SKColor(161,79,34),"incomplete HEX retains the last usable colour");
            vm.ColorHex=null!; Check(!vm.IsColorHexValid,"clearing a HEX field is safe");
            vm.Pick(SKColors.Red); Check(vm.ColorHex=="#FF0000" && vm.IsColorHexValid,"pipette refreshes the custom colour field");
        }
        var disposed=new RasterDocument(64,64,SKColors.White);
        foreach(var kind in Enum.GetValues<BrushKind>()) { disposed.BeginBrush(new(20,20),kind,20,SKColors.Blue,255); disposed.Cancel(); }
        disposed.Dispose(); disposed.Dispose();
        bool throws=false; try { using var image=disposed.Snapshot(); } catch(ObjectDisposedException) { throws=true; }
        Check(throws,"all brush previews can be cancelled and the document disposed idempotently");
    }
    static SKBitmap CreatePadded()
    {
        var b=new SKBitmap(new SKImageInfo(17,9,SKColorType.Bgra8888,SKAlphaType.Premul),96); b.Erase(SKColors.White); return b;
    }
}
