using System.Diagnostics;
using System.Text.Json;
using Paintly.Brushes;
using Paintly.Drawing;
using Paintly.Services;
using SkiaSharp;

static class Stage6Performance
{
    public static void Run(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        var results=new List<object>(); var files=new ImageFileService();
        foreach(var (width,height) in new[]{(1920,1080),(3840,2160)})
        {
            var timings=new Dictionary<string,double>();
            void Measure(string operation,Action action)
            { long start=Stopwatch.GetTimestamp(); action(); timings[operation]=Math.Round(Stopwatch.GetElapsedTime(start).TotalMilliseconds,2); }
            using(var warm=new RasterDocument(64,64,SKColors.White)) { warm.FloodFill(0,0,SKColors.Blue,255,0); }
            var process=Process.GetCurrentProcess(); process.Refresh(); long before=process.PrivateMemorySize64;
            var d=new RasterDocument(width,height,SKColors.White);
            try
            {
                Measure("RoundStrokeAndCommit",()=>
                {
                    d.BeginBrush(new(10,100),BrushKind.Round,24,SKColors.Blue,200,50);
                    for(int x=14;x<width-20;x+=4) d.Move(new(x,100+MathF.Sin(x/40f)*30));
                    d.FinishBrush(new(width-20,100)); d.Commit();
                });
                Measure("UndoRedo",()=> { d.Undo(); d.Redo(); });
                d.Undo();
                Measure("FillFullCanvas",()=>d.FloodFill(0,0,SKColors.DodgerBlue,255,0));
                if(d.Sample(width-1,height-1)!=SKColors.DodgerBlue) throw new Exception("Full-canvas benchmark fill failed.");
                string file=Path.Combine(directory,$"perf-{width}.png");
                Measure("SavePng",()=>files.SavePng(d,file));
                Measure("OpenPngIncludingAlphaScan",()=> { using var opened=files.Open(file); });
                Measure("Resize75Percent",()=>d.Resize(width*3/4,height*3/4));
                Measure("Rotate180",()=>d.Transform(ImageTransform.Rotate180));
                if(d.HistoryBytes>d.HistoryBudget) throw new Exception("History budget exceeded in benchmark.");
                process.Refresh();
                results.Add(new { Width=width,Height=height,TimingsMilliseconds=timings,HistoryBytes=d.HistoryBytes,
                    PrivateBytesBefore=before,PrivateBytesWithDocument=process.PrivateMemorySize64 });
                Console.WriteLine($"PERF {width}x{height}: fill {timings["FillFullCanvas"]} ms; open {timings["OpenPngIncludingAlphaScan"]} ms");
            }
            finally { d.Dispose(); }
        }
        File.WriteAllText(Path.Combine(directory,$"stage6-performance-{name}.json"),JsonSerializer.Serialize(new
        {
            Runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            Note="One warmed diagnostic run on the current computer, including raster copies and file I/O. Process memory includes runtime/caches. Not a Surface Go benchmark or a hard timing guarantee.",Results=results
        },new JsonSerializerOptions { WriteIndented=true }));
    }
}
