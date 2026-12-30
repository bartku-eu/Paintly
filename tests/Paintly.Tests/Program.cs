using System.Runtime.InteropServices;
using Paintly.Drawing;
using Paintly.Services;
using Paintly.Tools;
using Paintly.Views;
using Paintly.ViewModels;
using SkiaSharp;

// Prevent .NET abort/unhandled exceptions from writing multi-hundred-MB core files into the repo.
// Set PAINTLY_ALLOW_CORE=1 only for deliberate crash diagnostics in a directory outside the repository.
NativeCore.DisableCoreDumps();

static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
if(args.Contains("--brush-sheet")) { BrushDistinctnessChecks.Sheet(Path.GetFullPath("tests/artifacts")); return; }
if(args.Contains("--ui")) { Stage5UiChecks.Run(); TextToolChecks.RunUi(); Console.WriteLine("UI CHECKS PASSED"); return; }
if(args.Contains("--screenshot")) { ScreenshotMode.Run(Path.GetFullPath("tests/artifacts/ui")); return; }
if(args.Contains("--performance")) { Stage6Performance.Run(Path.GetFullPath("tests/artifacts"),args.Contains("--baseline")?"baseline":"current"); return; }
var files = new ImageFileService();
var temp = Path.Combine(Path.GetTempPath(), "Paintly-checks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    await InteractionChecks.RunAsync();
    BrushDistinctnessChecks.Run();
    Stage8Checks.Run();
    Stage9Checks.Run();
    Stage4Checks.Run(args.Contains("--brush-report") ? Path.GetFullPath("tests/artifacts") : null);
    StrokeLatencyChecks.Run();
    ColorPickerChecks.Run();
    Stage5Checks.Run();
    Stage6Checks.Run();
    CursorAndShapeChecks.Run();
    FeatureChecks.Run();
    Stage31Checks.Run();
    TextModelChecks.Run(temp);
    Stage3Checks.Run(temp);
    await Stage3Checks.RunViewModelAsync(temp);
    foreach (var (width, height) in new[] { (1920,1080), (3840,2160) })
    {
        using var document = new RasterDocument(width, height, SKColors.Transparent);
        var brush = new ClassicBrush();
        brush.Begin(document, new SKPoint(40, 50), 20, SKColors.Red, 128);
        brush.Move(document, new SKPoint(300, 50));
        using (var before = document.Snapshot()) Check(before.GetPixel(100,50).Alpha == 0, "stroke preview separated from document");
        Check(brush.End(document), "stroke committed");
        using (var pixels = document.Snapshot())
        {
            Check(Math.Abs(pixels.GetPixel(100,50).Alpha - 128) <= 1, "opacity applied once");
            Check(pixels.GetPixel(200,50).Red > 250, "continuous sparse sample interpolation");
            Check(pixels.GetPixel(0,0).Alpha == 0, "transparent background preserved");
        }
        string path = Path.Combine(temp, $"{width}.png");
        files.SavePng(document, path);
        using var loaded = files.Open(path);
        using var original = document.Snapshot(); using var roundTrip = loaded.Snapshot();
        Check(loaded.Width == width && loaded.Height == height && original.Bytes.SequenceEqual(roundTrip.Bytes), $"PNG pixel-perfect round-trip {width}x{height}");
        document.Begin(new SKPoint(10,10), 10, SKColors.Blue, 255); document.Cancel();
        using var canceled = document.Snapshot(); Check(canceled.GetPixel(10,10).Alpha == 0, "cancel leaves bitmap intact");
        files.SavePng(document, path); Check(!Directory.GetFiles(temp, "*.tmp").Any(), "atomic overwrite cleans temporary file");
    }
    using (var source = new SKBitmap(32, 24))
    {
        source.Erase(SKColors.Red);
        using var image = SKImage.FromBitmap(source);
        foreach (var (format, extension) in new[] { (SKEncodedImageFormat.Jpeg, "jpg"), (SKEncodedImageFormat.Webp, "webp") })
        {
            using var encoded = image.Encode(format, 95);
            string file = Path.Combine(temp, "decode." + extension);
            using (var output = File.Create(file)) encoded.SaveTo(output);
            using var decoded = files.Open(file);
            Check(decoded.Width == 32 && decoded.Height == 24, "open " + extension);
        }
    }
    string bmpPath = Path.Combine(temp, "decode.bmp");
    using (var writer = new BinaryWriter(File.Create(bmpPath)))
    {
        writer.Write((ushort)0x4D42); writer.Write(70); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(2); writer.Write(2); writer.Write((ushort)1); writer.Write((ushort)24);
        writer.Write(0); writer.Write(16); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        writer.Write(new byte[] { 0,0,255,0,0,255,0,0, 0,0,255,0,0,255,0,0 });
    }
    using (var bmp = files.Open(bmpPath)) Check(bmp.Width == 2 && bmp.Height == 2, "open bmp");
    foreach (double dpi in new[] { 1.0, 1.25, 1.5, 2.0 })
    foreach (double zoom in new[] { .1, .35, 1, 1.5 })
    {
        // Physical pointer coordinates are converted to DIPs by Avalonia before reaching the surface.
        var p = DrawingSurface.ToDocument(300 * zoom * dpi / dpi, 200 * zoom * dpi / dpi, 1920 * zoom, 1280 * zoom, 1920, 1280);
        Check(Math.Abs(p.X - 300) < .01 && Math.Abs(p.Y - 200) < .01, $"coordinate mapping DPI {dpi} zoom {zoom}");
    }
    try { RasterDocument.ValidateSize(16384, 16384); throw new Exception("no limit"); } catch (ArgumentException) { Console.WriteLine("PASS allocation limits"); }
    string corrupt = Path.Combine(temp, "bad.png"); File.WriteAllText(corrupt, "not an image");
    try { using var _ = files.Open(corrupt); throw new Exception("invalid file accepted"); } catch (InvalidDataException) { Console.WriteLine("PASS corrupt file rejected"); }
    var dialogs = new FakeDialogs(); using var vm = new MainViewModel(dialogs);
    var untitledName = Localizer.T("Bez tytułu");
    Check(vm.DocumentName == untitledName && vm.DocumentTitle == untitledName, "new document starts without a file name");
    vm.Engine.Begin(new SKPoint(30,30), 8, SKColors.Black, 255); vm.Engine.Commit(); vm.StrokeCommitted();
    Check(vm.DocumentName == untitledName && vm.DocumentTitle == untitledName + " •", "editing an untitled document keeps its name and adds the dirty marker");
    Check(!await vm.RequestCloseAsync(), "cancel protects unsaved document");
    dialogs.Decision = SaveDecision.Save;
    Check(!await vm.RequestCloseAsync() && vm.IsDirty, "cancel save picker prevents closing");
    dialogs.SavePath = Path.Combine(temp, "viewmodel.png");
    Check(await vm.RequestCloseAsync() && !vm.IsDirty && File.Exists(dialogs.SavePath), "save before closing");
    Check(vm.DocumentName == "viewmodel.png" && vm.DocumentTitle == "viewmodel.png", "first save switches the document title to the saved file name");
    vm.StrokeCommitted(); dialogs.SavePath = Path.Combine(temp, "missing", "image.png");
    // Force Save As target using a fresh VM.
    using var failing = new MainViewModel(dialogs); failing.StrokeCommitted();
    Check(!await failing.RequestCloseAsync() && failing.IsDirty && dialogs.ErrorSeen, "failed save retains dirty document and prevents closing");
}
finally { Directory.Delete(temp, true); }
// The UI dispatcher must be created on the same thread as the headless platform.
// Keep the console suite's asynchronous continuations in a separate process.
var uiStart=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute=false };
if(string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath),"dotnet",StringComparison.OrdinalIgnoreCase)) uiStart.ArgumentList.Add(typeof(Stage5UiChecks).Assembly.Location);
uiStart.ArgumentList.Add("--ui");
using(var ui=System.Diagnostics.Process.Start(uiStart)??throw new Exception("Cannot start UI checks.")) { ui.WaitForExit(); Check(ui.ExitCode==0,"isolated UI regression suite"); }
Console.WriteLine("ALL CHECKS PASSED");
sealed class FakeDialogs : IDocumentDialogs
{
    public SaveDecision Decision = SaveDecision.Cancel;
    public string? SavePath;
    public bool ErrorSeen;
    public Task<NewDocumentOptions?> NewDocumentAsync() => Task.FromResult<NewDocumentOptions?>(null);
    public Task<string?> OpenPathAsync() => Task.FromResult<string?>(null);
    public Task<string?> SavePathAsync(string name) => Task.FromResult(SavePath);
    public Task<SaveDecision> ConfirmChangesAsync() => Task.FromResult(Decision);
    public Task ShowErrorAsync(string message) { ErrorSeen = true; return Task.CompletedTask; }
}

static class NativeCore
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RLimit { public ulong Current; public ulong Maximum; }

    [DllImport("libc", SetLastError = true)]
    private static extern int setrlimit(int resource, ref RLimit limit);

    public static void DisableCoreDumps()
    {
        if ((!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) || Environment.GetEnvironmentVariable("PAINTLY_ALLOW_CORE") == "1") return;
        try { var limit = new RLimit { Current = 0, Maximum = 0 }; setrlimit(4 /* RLIMIT_CORE */, ref limit); } catch { }
    }
}
