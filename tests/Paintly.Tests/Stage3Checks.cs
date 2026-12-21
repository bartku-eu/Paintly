using Paintly.Drawing;
using Paintly.Services;
using Paintly.Tools;
using Paintly.ViewModels;
using SkiaSharp;
static class Stage3Checks
{
    static void Check(bool condition,string name) { if(!condition) throw new Exception(name); Console.WriteLine("PASS "+name); }
    static byte[] Pixels(RasterDocument d) { using var b=d.Snapshot(); return b.Bytes; }
    static ToolOptions Options(ShapeKind shape=ShapeKind.Rectangle,bool fill=false) => new(SKColors.Red,3,255,shape,fill,0,"Paintly","Segoe UI",18,false,false);
    static ToolContext Context(RasterDocument d,ToolOptions? options=null,Action<SelectionRegion?>? select=null) => new(d,options??Options(),d.ClipRegion,select??(_=>{}),_=>{},a=>a(),()=>{});
    private static async Task Execute(AsyncCommand command,MainViewModel vm)
    {
        Check(command.CanExecute(null),"command available"); command.Execute(null);
        var timeout=DateTime.UtcNow.AddSeconds(10);
        while(vm.IsBusy) { if(DateTime.UtcNow>timeout) throw new TimeoutException(); await Task.Delay(5); }
    }
    public static async Task RunViewModelAsync(string temp)
    {
        var dialogs=new EditingDialogs { Path=System.IO.Path.Combine(temp,"editing-state.png") };
        using var vm=new MainViewModel(dialogs);
        await vm.EditFromToolAsync(()=> { vm.Engine.Begin(new(10,10),6,SKColors.Red,255); vm.Engine.Commit(); });
        await Execute(vm.SaveCommand,vm); Check(!vm.IsDirty,"save marks history revision clean");
        await vm.EditFromToolAsync(()=> { vm.Engine.Begin(new(40,40),6,SKColors.Blue,255); vm.Engine.Commit(); });
        Check(vm.IsDirty,"edit after save is dirty"); await Execute(vm.UndoCommand,vm); Check(!vm.IsDirty,"undo to saved revision is clean");
        await Execute(vm.RedoCommand,vm); Check(vm.IsDirty,"redo beyond saved revision is dirty");
        vm.Selection=SelectionRegion.Rectangle(new(0,0),new(100,90));
        await Execute(vm.CopyCommand,vm); Check(dialogs.Clipboard is { Length:>0 } && vm.Selection is not null,"copy retains active selection");
        await Execute(vm.CutCommand,vm); Check(vm.Engine.Sample(10,10)==SKColors.White,"cut restores document background after clipboard success");
        await Execute(vm.PasteCommand,vm); Check(vm.Engine.Sample(10,10).Red==255,"paste through dialog adapter restores image");
        await Execute(vm.CropCommand,vm); Check(vm.Engine.Width==100 && vm.Engine.Height==90,"crop command uses retained selection");
        await Execute(vm.UndoCommand,vm); Check(vm.Engine.Width==1920 && vm.Engine.Height==1280,"undo crop command restores document dimensions");
        await Execute(vm.ResizeCommand,vm); Check(vm.Engine.Width==320 && vm.Engine.Height==200,"resize dialog applies dimensions");
        await Execute(vm.RotateRightCommand,vm); Check(vm.Engine.Width==200 && vm.Engine.Height==320,"rotation command changes dimensions");
        dialogs.Path=System.IO.Path.Combine(temp,"unsupported.tiff");
        await Execute(vm.SaveAsCommand,vm); Check(vm.IsDirty && dialogs.Errors>0,"unsupported export retains dirty document");
    }
    private sealed class EditingDialogs : IDocumentDialogs
    {
        public string? Path; public byte[]? Clipboard; public int Errors;
        public Task<NewDocumentOptions?> NewDocumentAsync()=>Task.FromResult<NewDocumentOptions?>(null);
        public Task<string?> OpenPathAsync()=>Task.FromResult<string?>(null);
        public Task<string?> SavePathAsync(string name)=>Task.FromResult(Path);
        public Task<SaveDecision> ConfirmChangesAsync()=>Task.FromResult(SaveDecision.Cancel);
        public Task ShowErrorAsync(string message) { Errors++; return Task.CompletedTask; }
        public Task<NewDocumentOptions?> ResizeAsync(int width,int height)=>Task.FromResult<NewDocumentOptions?>(new(320,200,false));
        public Task SetClipboardImageAsync(byte[] png) { Clipboard=png; return Task.CompletedTask; }
        public Task<byte[]?> GetClipboardImageAsync()=>Task.FromResult(Clipboard);
    }
    public static void Run(string temp)
    {
        using(var d=new RasterDocument(32,32,SKColors.White))
        {
            var initial=Pixels(d); d.Begin(new(5,5),5,SKColors.Red,255); d.Move(new(20,20)); d.Commit(); var drawn=Pixels(d); long r=d.Revision;
            Check(d.Undo() && Pixels(d).SequenceEqual(initial) && d.Revision==0,"undo restores pixels and revision");
            Check(d.Redo() && Pixels(d).SequenceEqual(drawn) && d.Revision==r,"redo restores pixels and revision");
            d.Undo(); d.Begin(new(25,5),4,SKColors.Blue,255); d.Commit(); Check(!d.CanRedo && d.Revision!=r,"new branch clears redo and has unique revision");
            var before=Pixels(d); try { d.Edit(canvas=>throw new IOException("edit failed")); } catch(IOException) { }
            Check(Pixels(d).SequenceEqual(before),"failed edit preserves bitmap");
        }
        using(var d=new RasterDocument(32,32,SKColors.White,32*32*4*2))
        {
            for(int i=0;i<8;i++) { d.Begin(new(3+i,3),2,SKColors.Blue,255); d.Commit(); }
            Check(d.HistoryBytes<=d.HistoryBudget,"history respects byte budget");
            int count=0; while(d.Undo()) count++; Check(count==2 && d.HistoryBytes<=d.HistoryBudget,"eviction retains recent steps and bounds redo");
        }
        using(var d=new RasterDocument(3840,2160,SKColors.White,70L*1024*1024))
        {
            for(int i=0;i<4;i++) { d.Begin(new(10+i,10),4,SKColors.Red,255); d.Commit(); }
            Check(d.HistoryBytes<=d.HistoryBudget && d.Undo() && d.Redo(),"4K history budget and navigation");
        }
        using(var d=new RasterDocument(6,4,SKColors.Transparent))
        {
            d.Edit(canvas=>{ using var p=new SKPaint { Color=SKColors.Red }; canvas.DrawRect(0,0,2,1,p); });
            var original=Pixels(d);
            d.Transform(ImageTransform.RotateRight);
            using(var b=d.Snapshot()) Check(d.Width==4 && d.Height==6 && b.GetPixel(3,0).Red==255,"rotate right maps pixels and dimensions");
            Check(d.Undo() && d.Width==6 && Pixels(d).SequenceEqual(original),"undo dimension-changing transform");
            d.Redo(); for(int i=0;i<3;i++) d.Transform(ImageTransform.RotateRight);
            Check(Pixels(d).SequenceEqual(original),"four rotations are lossless");
            d.Transform(ImageTransform.FlipHorizontal); d.Transform(ImageTransform.FlipHorizontal); d.Transform(ImageTransform.FlipVertical); d.Transform(ImageTransform.FlipVertical);
            Check(Pixels(d).SequenceEqual(original),"double flips are lossless");
            d.Transform(ImageTransform.RotateLeft); d.Transform(ImageTransform.RotateRight); d.Transform(ImageTransform.Rotate180); d.Transform(ImageTransform.Rotate180);
            Check(Pixels(d).SequenceEqual(original),"left/right and 180-degree rotations");
            d.Resize(12,8); Check(d.Width==12 && d.Height==8 && d.Undo() && Pixels(d).SequenceEqual(original),"resize is undoable");
        }
        using(var b=new SKBitmap(2,1))
        {
            b.SetPixel(0,0,SKColors.Red); b.SetPixel(1,0,SKColors.Blue);
            using var d=new RasterDocument(b.Copy()); d.Resize(3,1); using var scaled=d.Snapshot(); var mid=scaled.GetPixel(1,0);
            Check(mid.Red>50 && mid.Blue>50,"resize interpolates rather than nearest neighbour");
        }
        using(var d=new RasterDocument(12,10,SKColors.White))
        {
            d.Edit(canvas=>{ using var p=new SKPaint { Color=SKColors.Black }; canvas.DrawRect(6,0,1,10,p); });
            d.FloodFill(2,2,SKColors.Red,255,0);
            Check(d.Sample(0,0)==SKColors.Red && d.Sample(9,2)==SKColors.White && d.Sample(6,2)==SKColors.Black,"bucket respects connected boundaries");
            d.ClipRegion=SelectionRegion.Rectangle(new(8,2),new(11,7)); d.FloodFill(9,3,SKColors.Blue,255,0);
            Check(d.Sample(9,3)==SKColors.Blue && d.Sample(9,0)==SKColors.White,"bucket respects selection");
            d.ClipRegion=null; var erase=new EraserTool(); var c=Context(d); erase.Begin(c,new(2,2)); erase.End(c,new(2,2));
            Check(d.Sample(2,2)==SKColors.White && d.Undo() && d.Sample(2,2)==SKColors.Red,"eraser restores white background and is undoable");
        }
        using(var d=new RasterDocument(4,1,SKColors.White))
        {
            d.Edit(canvas=>{ using var p=new SKPaint{Color=new SKColor(245,245,245)}; canvas.DrawRect(1,0,1,1,p); });
            d.FloodFill(0,0,SKColors.Red,255,9); Check(d.Sample(1,0).Red==245,"bucket low tolerance excludes near colour");
            d.Undo(); d.FloodFill(0,0,SKColors.Blue,255,10); Check(d.Sample(1,0)==SKColors.Blue,"bucket tolerance includes near colour");
        }
        using(var d=new RasterDocument(20,20,SKColors.Transparent))
        {
            d.Edit(canvas=>canvas.Clear(SKColors.Red));
            var region=new SelectionRegion([new(2,2),new(12,2),new(2,12)]);
            using var extracted=d.Extract(region);
            Check(extracted.Width==10 && extracted.GetPixel(0,0).Red==255 && extracted.GetPixel(9,9).Alpha==0,"lasso copy preserves mask and bounds");
            d.MoveSelection(region,5,0); Check(d.Sample(3,3).Alpha==0 && d.Sample(8,3).Red==255,"move selection cuts and pastes atomically");
            d.Undo(); Check(d.Sample(3,3)==SKColors.Red,"undo move restores source");
            d.Crop(region); Check(d.Width==10 && d.Height==10 && d.Sample(9,9).Alpha==0,"lasso crop keeps transparency");
            d.Undo(); Check(d.Width==20 && d.Height==20,"undo crop restores dimensions");
            d.Delete(region); Check(d.Sample(3,3).Alpha==0 && d.Sample(15,15)==SKColors.Red,"delete only selected pixels");
            d.Paste(extracted,5,5); Check(d.Sample(5,5).Red==255,"paste uses supplied origin");
        }
        foreach(var shape in Enum.GetValues<ShapeKind>().Where(s=>s is not (ShapeKind.Curve or ShapeKind.Polygon)))
        {
            using var d=new RasterDocument(80,80,SKColors.Transparent); var t=new ShapeTool(); var c=Context(d,Options(shape,true));
            t.Begin(c,new(10,10)); t.End(c,new(60,60)); using var bitmap=d.Snapshot();
            Check(bitmap.Bytes.Any(v=>v!=0) && d.CanUndo,"raster shape "+shape);
        }
        using(var d=new RasterDocument(80,80,SKColors.Transparent))
        {
            var c=Context(d,Options(ShapeKind.Polygon,true)); var t=new PolygonTool();
            t.Begin(c,new(10,10)); t.Begin(c,new(60,10)); t.Begin(c,new(10,60));
            Check(d.Revision==0,"polygon waits for explicit completion"); t.Complete(c);
            Check(d.Sample(20,20).Red==255 && d.Revision==1,"polygon commits chosen vertices");
            d.Undo(); var curve=new CurveTool(); c=Context(d,Options(ShapeKind.Curve));
            curve.Begin(c,new(5,40)); curve.End(c,new(65,40)); Check(d.Revision==0,"curve waits for control point");
            curve.Begin(c,new(35,0)); curve.End(c,new(35,0)); Check(d.Sample(35,20).Alpha>0 && d.Sample(35,40).Alpha==0,"curve uses chosen control point");
        }
        using(var d=new RasterDocument(160,80,SKColors.Transparent))
        {
            var c=Context(d); new TextTool().Begin(c,new(5,35)); using var bitmap=d.Snapshot();
            Check(bitmap.Bytes.Any(v=>v!=0) && d.CanUndo,"text rasterizes with font");
        }
        var service=new ImageFileService();
        using(var d=new RasterDocument(13,7,SKColors.Transparent))
        {
            d.Begin(new(3,3),3,SKColors.Red,255); d.Commit();
            foreach(var extension in new[]{"png","jpg","bmp","webp"})
            {
                string path=Path.Combine(temp,"export."+extension); service.Save(d,path); using var opened=service.Open(path);
                Check(opened.Width==13 && opened.Height==7,"export reopens "+extension);
                if(extension is "jpg" or "bmp") Check(opened.Sample(12,6).Alpha==255 && opened.Sample(12,6).Red>240,"export white matte "+extension);
                else Check(opened.Sample(12,6).Alpha==0,"export alpha "+extension);
            }
        }
    }
}



