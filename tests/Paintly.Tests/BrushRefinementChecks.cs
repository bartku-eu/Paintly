using Paintly.Brushes;
using Paintly.Drawing;
using SkiaSharp;

static class BrushRefinementChecks
{
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }
    public static void Run()
    {
        foreach (float size in new[] { 8f, 24f, 80f, 150f })
        {
            var density = new List<double>();
            foreach (byte opacity in new byte[] { 51, 128, 255 })
            {
                using var d = new RasterDocument(360, 300, SKColors.Transparent);
                d.BeginBrush(new(30, 150), BrushKind.Airbrush, size, SKColors.Blue, opacity, seed: 42);
                d.FinishBrush(new(330, 150)); d.Commit();
                using var b = d.Snapshot();
                double sum = 0;
                for (int x = 80; x < 280; x++) for (int y = 149; y <= 150; y++) sum += b.GetPixel(x, y).Alpha;
                density.Add(sum / 400);
            }
            Check(density[2] > 130 && density[2] > density[0] * 4 && density[1] > density[0] * 2,
                $"airbrush has visible body and distinct 20/50/100% opacity at {size}px");
        }
        using (var d = new RasterDocument(300, 160, SKColors.White))
        {
            d.BeginBrush(new(30, 80), BrushKind.Airbrush, 40, SKColors.Blue, 255, seed: 42);
            d.FinishBrush(new(270, 80)); d.Commit();
            Check(d.Sample(150, 80).Red + 40 < d.Sample(150, 95).Red && d.Sample(150, 101) == SKColors.White,
                "airbrush keeps a soft falloff within the selected size");
            using var small = new SKBitmap(105, 56); using var c = new SKCanvas(small);
            d.Render(c, 105, 56);
            Check(small.GetPixel(52, 28).Red < 130, "airbrush remains visible at 35% canvas zoom");
        }
        int PenWidth(bool down, bool dense)
        {
            using var d = new RasterDocument(120, 240, SKColors.Transparent);
            var start = new SKPoint(60, down ? 20 : 220);
            var end = new SKPoint(60, down ? 220 : 20);
            d.BeginBrush(start, BrushKind.FountainPen, 32, SKColors.Blue, 255, 50);
            if (dense) for (int step = 1; step < 200; step++) d.Move(new(60, start.Y + step * (down ? 1 : -1)));
            d.FinishBrush(end); d.Commit();
            return Enumerable.Range(0, 120).Count(x => d.Sample(x, 120).Alpha > 120);
        }
        int thick = PenWidth(true, false), thin = PenWidth(false, false);
        Check(thick > thin * 3 && thin >= 2, "pen has full downstrokes and fine but continuous upstrokes");
        Check(PenWidth(true, true) == thick && PenWidth(false, true) == thin,
            "pen direction and width do not depend on event frequency");
        using (var d = new RasterDocument(120, 260, SKColors.Transparent))
        {
            d.BeginBrush(new(60, 20), BrushKind.FountainPen, 32, SKColors.Blue, 255);
            d.Move(new(60, 225)); d.FinishBrush(new(60, 35)); d.Commit();
            Check(d.Sample(60, 120).Alpha == 255, "pen reversal keeps a continuous ink line");
        }
    }

    public static void CreateSheet(string directory)
    {
        using var b = new SKBitmap(1080, 650); using var c = new SKCanvas(b); c.Clear(SKColors.White);
        using var face = SKTypeface.FromFamilyName("Segoe UI"); using var title = new SKFont(face, 24);
        using var font = new SKFont(face, 18); using var p = new SKPaint { Color = new SKColor(25, 40, 60), IsAntialias = true };
        c.DrawText("Paintly — aerograf i pióro", 28, 38, SKTextAlign.Left, title, p);
        int row = 0;
        foreach (int percent in new[] { 20, 50, 100 })
        {
            using var d = new RasterDocument(800, 75, SKColors.White);
            d.BeginBrush(new(25, 38), BrushKind.Airbrush, 40, SKColors.DodgerBlue, (byte)Math.Round(percent * 2.55), seed: 42);
            d.FinishBrush(new(770, 38)); d.Commit();
            c.DrawText($"Aerograf {percent}%", 28, 104 + row * 78, SKTextAlign.Left, font, p);
            using var pixels = d.Snapshot(); c.DrawBitmap(pixels, 240, 60 + row * 78);
            row++;
        }
        row = 0;
        foreach (var kind in new[] { BrushKind.Round, BrushKind.FountainPen })
        {
            using var d = new RasterDocument(800, 150, SKColors.White);
            SKPoint Point(int x) => new(x, 75 + MathF.Sin((x - 25) / 28f) * 48);
            d.BeginBrush(Point(25), kind, 32, SKColors.DodgerBlue, 255, 40);
            for (int x = 28; x < 770; x += 3) d.Move(Point(x));
            d.FinishBrush(Point(770)); d.Commit();
            c.DrawText(kind == BrushKind.FountainPen ? "Pióro wieczne" : "Pisak", 28, 379 + row * 145, SKTextAlign.Left, font, p);
            using var pixels = d.Snapshot(); c.DrawBitmap(pixels, 240, 300 + row * 145);
            row++;
        }
        using var image = SKImage.FromBitmap(b); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var output = File.Create(Path.Combine(directory, "stage4-airbrush-ink.png")); png.SaveTo(output);
    }
}
