using Paintly.Drawing;
using Paintly.Tools;
using Paintly.ViewModels;
using Paintly.Services;
using SkiaSharp;
static class Stage31Checks
{
    static void Check(bool ok,string name) { if(!ok) throw new Exception(name); Console.WriteLine("PASS "+name); }
    static bool Same(SKColor a,SKColor b)=>a.Alpha==b.Alpha && (a.Alpha==0 || a==b);
    static SKBitmap Render(RasterDocument d) { var bitmap=new SKBitmap(d.Width,d.Height); using var canvas=new SKCanvas(bitmap); d.Render(canvas,d.Width,d.Height); return bitmap; }
    public static void Run()
    {
        foreach(var bg in new[]{SKColors.White,SKColors.Transparent})
        {
            using var d=new RasterDocument(64,64,bg);
            d.Begin(new(20,20),12,SKColors.Red,255); d.Commit();
            d.Begin(new(20,20),12,SKColors.Blue,255,true);
            using(var preview=Render(d)) Check(preview.GetPixel(20,20).Red>200,"eraser preview shows background");
            Check(d.Sample(20,20).Red==255 && d.Sample(20,20).Green==0,"eraser preview leaves document untouched");
            d.Commit(); Check(Same(d.Sample(20,20),bg),"eraser honours document background "+bg);
            d.Undo(); Check(d.Sample(20,20)==SKColors.Red && d.EraseColor==bg,"undo keeps erasure policy");
            d.Resize(80,80); d.Undo(); Check(d.EraseColor==bg,"resize history keeps background policy");
        }
        foreach(var bg in new[]{SKColors.Transparent,SKColors.White})
        {
            using var d=new RasterDocument(80,80,bg);
            d.Edit(canvas=>{ using var paint=new SKPaint { Color=SKColors.Red,IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeWidth=9 }; canvas.DrawCircle(39.3f,39.7f,28.2f,paint); });
            d.FloodFill(39,39,SKColors.Red,255,32);
            bool solid=true;
            for(int y=0;y<80;y++) for(int x=0;x<80;x++)
            {
                float distance=MathF.Sqrt(MathF.Pow(x+.5f-39.3f,2)+MathF.Pow(y+.5f-39.7f,2));
                if(distance<28.2f-4.5f+.3f) { var c=d.Sample(x,y); solid &= c.Alpha==255 && c.Red>250 && c.Green<5 && c.Blue<5; }
            }
            Check(solid,"bucket closes anti-aliased inner fringe "+bg);
            Check(Same(d.Sample(0,0),bg),"bucket does not cross outline "+bg);
            Check(d.Undo(),"fringe fill is one undo step");
        }
        using(var d=new RasterDocument(40,30,SKColors.White))
        {
            d.Edit(canvas=>{ using var p=new SKPaint { Color=SKColors.Blue }; canvas.DrawRect(3,3,6,6,p); });
            long revision=d.Revision;
            var region=SelectionRegion.Rectangle(new(3,3),new(9,9));
            d.BeginMovePreview(region); d.UpdateMovePreview(12,4);
            using(var preview=Render(d)) { Check(preview.GetPixel(4,4)==SKColors.White && preview.GetPixel(16,8)==SKColors.Blue,"moving preview shows pixels and vacated background"); }
            Check(d.Sample(4,4)==SKColors.Blue && d.Sample(16,8)==SKColors.White && d.Revision==revision,"moving preview neither edits nor creates history");
            d.Cancel(); using(var restored=Render(d)) Check(restored.GetPixel(4,4)==SKColors.Blue,"Escape cancels moving preview");
            d.BeginMovePreview(region); d.UpdateMovePreview(12,4);
            using var before=Render(d); d.MoveSelection(region,12,4); using var after=Render(d);
            Check(before.Bytes.SequenceEqual(after.Bytes),"moving preview matches committed raster");
            d.Undo(); Check(d.Sample(4,4)==SKColors.Blue,"moving commit undo restores source");
        }
        using(var d=new RasterDocument(200,90,SKColors.White))
        {
            var options=new ToolOptions(SKColors.Blue,3,180,ShapeKind.Rectangle,false,32,"Podgląd","Segoe UI",26,true,false);
            using var preview=new SKBitmap(200,90); using(var canvas=new SKCanvas(preview)) { canvas.Clear(SKColors.White); TextPainter.Draw(canvas,options,new(4,45)); }
            d.Edit(canvas=>TextPainter.Draw(canvas,options,new(4,45)));
            using var actual=d.Snapshot(); Check(preview.Bytes.SequenceEqual(actual.Bytes),"text preview and placement share exact rasterization");
        }
        using(var vm=new MainViewModel(new Dialogs()))
        {
            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Ołówek"); vm.SelectedTool=vm.Tools.First(t=>t.Name=="Wiadro");
            Check(vm.ActiveBrush.Name=="Ołówek" && vm.SelectedTool.Name=="Wiadro","group retains last chosen drawing tool independently");
            vm.SelectedTool=vm.Tools.First(t=>t.Name=="Kadrowanie"); Check(vm.IsCropTool && vm.CropButtonText.Contains("Zastosuj"),"crop has explicit apply state");
        }
    }
    sealed class Dialogs : IDocumentDialogs
    {
        public Task<NewDocumentOptions?> NewDocumentAsync()=>Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync()=>Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name)=>Task.FromResult<string?>(null);
        public Task<SaveDecision> ConfirmChangesAsync()=>Task.FromResult(SaveDecision.Cancel);
        public Task ShowErrorAsync(string message)=>Task.CompletedTask;
    }
}

