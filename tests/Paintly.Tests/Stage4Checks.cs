using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Paintly.Brushes;
using Paintly.Drawing;
using Paintly.Tools;
using Paintly.Models;
using Paintly.Views;
using SkiaSharp;

static class Stage4Checks
{
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); }
    static RasterDocument Stroke(BrushKind kind, bool dense = false, float stabilization = 0, byte opacity = 170)
    {
        var d = new RasterDocument(256, 100, SKColors.Transparent);
        d.BeginBrush(new(20, 50), kind, 28, SKColors.DodgerBlue, opacity, stabilization, seed: 42);
        if (dense) for (int x = 21; x <= 230; x++) d.Move(new(x, 50));
        else d.Move(new(230, 50));
        d.FinishBrush(new(230, 50)); d.Commit(); return d;
    }
    static SKBitmap Render(RasterDocument d)
    {
        var b = new SKBitmap(d.Width, d.Height);
        using var c = new SKCanvas(b); d.Render(c, d.Width, d.Height); return b;
    }
    static long Alpha(SKBitmap b) => b.Pixels.Sum(c => (long)c.Alpha);
    public static void Run(string? reportDirectory)
    {
        var hashes = new HashSet<string>();
        foreach (var preset in BrushCatalog.Items)
        {
            var descriptor = new ToolDescriptor(preset.Name, "M3,3 L20,20", "Rysowanie");
            Check(descriptor.IsAvailable && ToolFactory.Create(preset.Name, ShapeKind.Rectangle, false) is BrushTool,
                "artistic tool is enabled and mapped: " + preset.Name);
            using (var cursor = CursorArtwork.Render(descriptor, out var hotspot))
                Check(cursor.GetPixel(hotspot.X, hotspot.Y).Alpha > 0, "artistic cursor uses its visible tip: " + preset.Name);

            using var d = Stroke(preset.Kind);
            using var pixels = d.Snapshot();
            hashes.Add(Convert.ToHexString(SHA256.HashData(pixels.Bytes)));
            byte ceiling = preset.StrokeOpacity(170);
            Check(pixels.Pixels.Any(c => c.Alpha > 0) && pixels.Pixels.Max(c => c.Alpha) <= ceiling,
                "brush paints within selected opacity: " + preset.Name);
            Check(Enumerable.Range(25, 200).All(x => pixels.GetPixel(x, 50).Alpha > 0)
                || preset.Kind is BrushKind.Crayon or BrushKind.Pastel or BrushKind.Charcoal or BrushKind.Airbrush,
                "sparse samples produce a continuous stroke: " + preset.Name);
            Check(d.Undo() && !d.CanUndo, "one stroke is one undo step: " + preset.Name);
            using (var undone = d.Snapshot()) Check(Alpha(undone) == 0, "undo fully removes stroke: " + preset.Name);
            d.Redo(); using (var redone = d.Snapshot()) Check(pixels.Bytes.SequenceEqual(redone.Bytes), "redo restores texture exactly: " + preset.Name);

            foreach (float smoothing in new[] { 0f, 75f })
            {
                using var sparse = Stroke(preset.Kind, false, smoothing);
                using var dense = Stroke(preset.Kind, true, smoothing);
                using var a = sparse.Snapshot(); using var b = dense.Snapshot();
                double error = a.Bytes.Zip(b.Bytes, (x, y) => Math.Abs(x - y)).Average();
                Check(error < .1, $"event-rate independent density and smoothing: {preset.Name}, {smoothing}% (mean error {error:F4})");
            }

            using var previewDoc = new RasterDocument(240, 100, SKColors.White);
            previewDoc.ClipRegion = SelectionRegion.Rectangle(new(40, 20), new(180, 80));
            previewDoc.BeginBrush(new(10, 50), preset.Kind, 30, SKColors.Red, 170, 80, seed: 7);
            previewDoc.Move(new(220, 50)); previewDoc.FinishBrush(new(220, 50));
            Check(previewDoc.Revision == 0 && !previewDoc.CanUndo && previewDoc.Sample(100, 50) == SKColors.White,
                "brush preview leaves document and history untouched: " + preset.Name);
            using var preview = Render(previewDoc); previewDoc.Commit(); using var committed = Render(previewDoc);
            Check(preview.Bytes.SequenceEqual(committed.Bytes), "preview matches commit: " + preset.Name);
            Check(previewDoc.Sample(35, 50) == SKColors.White && previewDoc.Sample(185, 50) == SKColors.White,
                "brush respects selection: " + preset.Name);
            long revision = previewDoc.Revision;
            previewDoc.BeginBrush(new(100, 40), preset.Kind, 40, SKColors.Blue, 255, seed: 2);
            previewDoc.Cancel(); previewDoc.PulseBrush();
            Check(previewDoc.Revision == revision && !previewDoc.HasStroke && !previewDoc.Commit(), "cancel clears brush resources and pending edit: " + preset.Name);

            using var dot = new RasterDocument(64, 64, SKColors.Transparent);
            dot.BeginBrush(new(32, 32), preset.Kind, 24, SKColors.Blue, 180, 100, seed: 3);
            dot.FinishBrush(new(32, 32)); dot.Commit();
            using var single = dot.Snapshot(); Check(Alpha(single) > 0, "click without movement paints: " + preset.Name);
        }
        Check(hashes.Count == BrushCatalog.Items.Count, "all brush styles have distinct raster output");
        using (var doc = new RasterDocument(120, 80, SKColors.White))
        {
            doc.Edit(canvas => { using var p = new SKPaint { Color = SKColors.Red }; canvas.DrawRect(20, 20, 40, 30, p); });
            using var before = doc.Snapshot();
            var region = SelectionRegion.Rectangle(new(15, 15), new(65, 55));
            doc.BeginMovePreview(region, alphaOnly: true);
            doc.UpdateMovePreview(35, 10);
            using var preview = doc.Snapshot();
            Check(preview.GetPixel(95, 45).Red > 200 && preview.GetPixel(20, 20).Red == 255,
                "alpha-aware move preview carries the object without its white background");
            doc.Cancel();
            doc.MoveSelection(region, 35, 10, alphaOnly: true);
            using var moved = doc.Snapshot();
            Check(moved.GetPixel(80, 45).Red > 200 && moved.GetPixel(35, 35).Red == 255 && moved.GetPixel(75, 25).Red == 255,
                "alpha-aware move leaves destination background outside the object untouched");
        }
        foreach (var (kind, special) in new[] { (BrushKind.Round, "rainbow"), (BrushKind.Round, "gold"), (BrushKind.Crayon, "rainbow"), (BrushKind.Pencil, "gold") })
        {
            using var d = new RasterDocument(420, 120, SKColors.White);
            d.BeginBrush(new(30, 60), kind, 28, SKColors.Blue, 255, special: special);
            for (int x = 60; x < 390; x += 2) d.Move(new(x, 60 + MathF.Sin(x / 30f) * 12));
            d.FinishBrush(new(390, 60)); d.Commit();
            using var pixels = d.Snapshot();
            var colors = new HashSet<int>();
            for (int x = 50; x < 380; x += 7)
            {
                var c = pixels.GetPixel(x, 60);
                if (c.Alpha > 80) colors.Add((c.Red >> 4) << 8 | (c.Green >> 4) << 4 | (c.Blue >> 4));
            }
            Check(colors.Count > (special == "gold" ? 1 : 4), $"{special} special paint renders along the stroke: {kind}");
            if (special == "gold")
                Check(pixels.Pixels.Any(c => c.Alpha > 120 && c.Red > 245 && c.Green > 235 && c.Blue > 190), $"gold paint contains bright sparkles: {kind}");
        }
        CheckSmoothing(); CheckMaterials(); BrushRefinementChecks.Run();
        if (reportDirectory is not null) { Directory.CreateDirectory(reportDirectory); CreateReport(reportDirectory); BrushRefinementChecks.CreateSheet(reportDirectory); }
    }

    static void CheckSmoothing()
    {
        List<SKPoint> Samples(float strength)
        {
            var samples = new List<SKPoint>();
            var path = new StrokePath(new(0, 50), 1, strength, (p, _) => samples.Add(p));
            for (int x = 4; x <= 400; x += 4) path.Move(new(x, 50 + (x % 8 == 0 ? 5 : -5)));
            path.Finish(new(400.3f, 53.7f)); return samples;
        }
        var raw = Samples(0); var smooth = Samples(85);
        double Jitter(List<SKPoint> p) => p.Where(p => p.X > 50 && p.X < 350).Average(p => Math.Pow(p.Y - 50, 2));
        Check(Jitter(smooth) < Jitter(raw) * .25, "stabilization reduces synthetic hand jitter by at least 75%");
        Check(SKPoint.Distance(smooth[^1], new(400.3f, 53.7f)) < .001, "stabilized tail reaches actual release point");
        var tiny = new List<SKPoint>(); var path = new StrokePath(new(10, 10), 2, 100, (p, _) => tiny.Add(p));
        path.Move(new(10.1f, 10.2f)); path.Finish(new(10.3f, 10.4f));
        Check(tiny.Count == 2 && tiny[^1] == new SKPoint(10.3f, 10.4f), "subpixel stroke keeps endpoint without duplicate click dabs");
        path.Move(new(80, 80)); path.Finish(new(90, 90)); Check(tiny.Count == 2, "finished stroke ignores subsequent pointer samples");
    }

    static void CheckMaterials()
    {
        using (var air = new RasterDocument(80, 80, SKColors.Transparent))
        {
            air.BeginBrush(new(40, 40), BrushKind.Airbrush, 40, SKColors.Blue, 190, seed: 42);
            using var once = Render(air);
            for (int i = 0; i < 20; i++) air.PulseBrush();
            using var held = Render(air);
            // White checker is brighter; accumulating blue spray lowers red and green.
            Check(held.Pixels.Sum(c => (long)c.Red) < once.Pixels.Sum(c => (long)c.Red), "stationary airbrush accumulates spray while held");
            air.FinishBrush(new(40, 40)); using var finished = Render(air);
            air.PulseBrush(); using var stopped = Render(air);
            Check(finished.Bytes.SequenceEqual(stopped.Bytes), "airbrush stops accumulating after release");
        }
        using (var marker = Stroke(BrushKind.Marker, opacity: 255))
        {
            byte first = marker.Sample(100, 50).Alpha;
            marker.BeginBrush(new(20, 50), BrushKind.Marker, 28, SKColors.DodgerBlue, 255, seed: 42);
            marker.FinishBrush(new(230, 50)); marker.Commit();
            Check(first is > 120 and < 160 && marker.Sample(100, 50).Alpha > first, "marker is translucent and separate strokes darken overlaps");
        }
        using (var ink = Stroke(BrushKind.FountainPen, opacity: 255))
        {
            using var b = ink.Snapshot();
            int Width(int x) => Enumerable.Range(0, b.Height).Count(y => b.GetPixel(x, y).Alpha > 100);
            Check(Width(24) < Width(150), "ink has a narrower beginning than the body");
        }
        using (var water = new RasterDocument(80, 80, SKColors.Transparent))
        {
            water.BeginBrush(new(40, 40), BrushKind.Watercolor, 40, SKColors.Blue, 255); water.FinishBrush(new(40, 40)); water.Commit();
            Check(water.Sample(40, 40).Alpha < water.Sample(55, 40).Alpha && water.Sample(55, 40).Alpha < 40,
                "watercolor wash has a light centre and darker translucent edge");
        }
        foreach (var kind in new[] { BrushKind.Crayon, BrushKind.Pastel })
        {
            using var d = Stroke(kind, opacity: 255); using var b = d.Snapshot();
            int holes = 0, paint = 0;
            for (int y = 45; y <= 55; y++) for (int x = 60; x < 200; x++)
                if (b.GetPixel(x, y).Alpha == 0) holes++; else paint++;
            Check(holes > 80 && paint > 300, "paper grain retains both gaps and pigment: " + kind);
        }
        long Nib(SKPoint a, SKPoint b)
        {
            using var d = new RasterDocument(200, 200, SKColors.Transparent);
            d.BeginBrush(a, BrushKind.Calligraphy, 36, SKColors.Blue, 255); d.FinishBrush(b); d.Commit();
            using var pixels = d.Snapshot(); return Alpha(pixels);
        }
        Check(Nib(new(40, 40), new(150, 150)) > Nib(new(40, 150), new(150, 40)) * 2,
            "calligraphy nib produces direction-dependent stroke width");
        using (var erase = new RasterDocument(80, 80, SKColors.White))
        {
            erase.Begin(new(30, 40), 35, SKColors.Red, 255); erase.Commit();
            erase.BeginBrush(new(30, 40), BrushKind.Round, 24, SKColors.Black, 255, 85, true);
            erase.FinishBrush(new(45, 40)); erase.Commit();
            Check(erase.Sample(30, 40) == SKColors.White, "stabilized eraser retains white-background policy");
        }
    }

    static void CreateReport(string directory)
    {
        var results = new List<object>();
        double pathLength = 0; var previous = new SKPoint(20, 300);
        for (int x = 24; x < 1850; x += 4)
        {
            var point = new SKPoint(x, 300 + MathF.Sin(x / 40f) * 80);
            pathLength += SKPoint.Distance(previous, point); previous = point;
        }
        pathLength += SKPoint.Distance(previous, new(1850, 300));
        using var sheet = new SKBitmap(1080, 1010); using var canvas = new SKCanvas(sheet); canvas.Clear(SKColors.White);
        using var face = SKTypeface.FromFamilyName("Segoe UI"); using var font = new SKFont(face, 22);
        using var label = new SKPaint { Color = new SKColor(25, 40, 60), IsAntialias = true };
        canvas.DrawText("Paintly — pędzle / etap 4", 28, 40, SKTextAlign.Left, font, label);
        using var small = new SKFont(face, 14);
        canvas.DrawText("Ten sam kolor i rozmiar 32 px • krycie 80% • stabilizacja 50%", 28, 65, SKTextAlign.Left, small, label);
        int row = 0;
        foreach (var preset in BrushCatalog.Items)
        {
            using var d = new RasterDocument(820, 90, SKColors.White);
            d.BeginBrush(new(30, 45 + MathF.Sin(30 / 33f) * 20), preset.Kind, 32, SKColors.DodgerBlue, 204, 50, seed: 42);
            for (int x = 31; x < 780; x += 3) d.Move(new(x, 45 + MathF.Sin(x / 33f) * 20));
            d.FinishBrush(new(780, 45 + MathF.Sin(780 / 33f) * 20)); d.Commit();
            canvas.DrawText(preset.Name, 28, 132 + row * 100, SKTextAlign.Left, font, label);
            using var pixels = d.Snapshot(); canvas.DrawBitmap(pixels, 230, 85 + row * 100);

            // Warm up first, then report median render time. This is diagnostic, not a timing assertion.
            using var perf = new RasterDocument(1920, 1280, SKColors.White);
            var times = new List<double>(); long allocated = 0;
            for (int repeat = 0; repeat < 6; repeat++)
            {
                perf.BeginBrush(new(20, 300), preset.Kind, 32, SKColors.Blue, 204, 50, seed: 42);
                long before = GC.GetAllocatedBytesForCurrentThread(); long start = Stopwatch.GetTimestamp();
                for (int x = 24; x < 1850; x += 4) perf.Move(new(x, 300 + MathF.Sin(x / 40f) * 80));
                perf.FinishBrush(new(1850, 300)); var elapsed = Stopwatch.GetElapsedTime(start);
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                if (repeat > 0) { times.Add(elapsed.TotalMilliseconds); allocated += bytes; }
                perf.Cancel();
            }
            times.Sort();
            results.Add(new { preset.Name, MedianStrokeMilliseconds = Math.Round(times[2], 3), MeanManagedMoveBytes = allocated / 5 });
            row++;
        }
        using var image = SKImage.FromBitmap(sheet); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using (var file = File.Create(Path.Combine(directory, "stage4-brushes.png"))) png.SaveTo(file);
        File.WriteAllText(Path.Combine(directory, "stage4-rendering.json"), JsonSerializer.Serialize(new
        {
            Environment = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            Canvas = "1920x1280", BrushSize = 32, Stabilization = 50,
            PathLengthPixels = Math.Round(pathLength),
            Note = "Median of 5 warmed CPU stroke rasterizations of the same sampled path. Excludes begin, commit, UI and GPU. Managed bytes do not measure native allocations. Not a Surface Go measurement.",
            Results = results
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("Brush report: " + Path.GetFullPath(directory));
    }
}
