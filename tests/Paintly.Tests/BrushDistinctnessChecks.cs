using Paintly.Brushes;
using SkiaSharp;

static class BrushDistinctnessChecks
{
    const int Width = 320, Height = 96;
    const float Size = 24;
    static readonly SKColor Ink = new(0x1E, 0x6F, 0xD9);

    public static SKBitmap Draw(BrushKind kind, SKColor background, Func<float, SKPoint> path, int steps = 90, byte opacity = 255)
    {
        var bitmap = new SKBitmap(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(background);
        var first = path(0);
        using var layer = new SKPaint { Color = SKColors.White.WithAlpha(BrushCatalog.Get(kind).StrokeOpacity(opacity)) };
        canvas.SaveLayer(layer);
        using var stroke = new BrushStroke(canvas, kind, first, Size, Ink, 0, 7);
        for (int i = 1; i < steps; i++) stroke.Move(path(i / (float)steps));
        stroke.Finish(path(1));
        canvas.Restore();
        return bitmap;
    }

    public static SKBitmap Horizontal(BrushKind kind) => Draw(kind, SKColors.Transparent, t => new(30 + t * 260, 48));
    public static SKBitmap Diagonal(BrushKind kind) => Draw(kind, SKColors.Transparent, t => new(40 + t * 200, 20 + t * 56));
    public static SKBitmap Wave(BrushKind kind) => Draw(kind, SKColors.Transparent, t => new(30 + t * 260, 48 + 22 * MathF.Sin(t * MathF.Tau * 1.5f)));

    /// <summary>Metrics that describe how a stroke looks, not where a single pixel falls.</summary>
    public readonly record struct Look(int Covered, double PartialShare, int MaxAlpha, double MeanInkAlpha, double EdgeRatio);

    public static Look Measure(SKBitmap bitmap)
    {
        int covered = 0, partial = 0, max = 0; long inkSum = 0; int inkCount = 0;
        for (int y = 0; y < bitmap.Height; y++)
            for (int x = 0; x < bitmap.Width; x++)
            {
                byte a = bitmap.GetPixel(x, y).Alpha;
                if (a == 0) continue;
                covered++;
                if (a is > 8 and < 247) partial++;
                if (a > max) max = a;
                inkSum += a; inkCount++;
            }
        double partialShare = covered == 0 ? 0 : partial / (double)covered;
        double meanInk = inkCount == 0 ? 0 : inkSum / (double)inkCount;
        return new Look(covered, partialShare, max, meanInk, 0);
    }

    public static void Sheet(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (var (name, background, textColor) in new[] { ("light", SKColors.White, SKColors.Black), ("dark", new SKColor(0x1F, 0x2A, 0x36), SKColors.White) })
        {
            const int rowHeight = Height, labelWidth = 150, columns = 3;
            var sheet = new SKBitmap(labelWidth + columns * Width + 20, rowHeight * 9 + 40, SKColorType.Bgra8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(sheet))
            {
                canvas.Clear(background);
                using var font = new SKFont(SKTypeface.Default, 16);
                using var text = new SKPaint { IsAntialias = true, Color = textColor };
                for (int row = 0; row < 9; row++)
                {
                    var kind = (BrushKind)row;
                    canvas.DrawText(BrushCatalog.Get(kind).Name, 8, row * rowHeight + 54, font, text);
                    var patterns = new[] { Horizontal(kind), Diagonal(kind), Wave(kind) };
                    for (int c = 0; c < columns; c++)
                    {
                        using var pattern = patterns[c];
                        canvas.DrawBitmap(pattern, labelWidth + c * Width, row * rowHeight + 20);
                    }
                    foreach (var pattern in patterns) pattern.Dispose();
                }
            }
            using var image = SKImage.FromBitmap(sheet);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var output = File.Create(Path.Combine(directory, $"brushes-comparison-{name}.png"));
            data.SaveTo(output);
            Console.WriteLine($"saved brushes-comparison-{name}.png");
        }
    }

    /// <summary>Soft-edge width and peak opacity measured across the stroke at its middle.</summary>
    public static (int SoftEdge, int Peak, int Body) Cross(SKBitmap bitmap)
    {
        int x = bitmap.Width / 2, soft = 0, peak = 0, body = 0;
        for (int y = 0; y < bitmap.Height; y++)
        {
            byte alpha = bitmap.GetPixel(x, y).Alpha;
            if (alpha is > 8 and < 247) soft++;
            if (alpha > 247) body++;
            peak = Math.Max(peak, alpha);
        }
        return (soft, peak, body);
    }

    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); Console.WriteLine("PASS " + label); }

    public static void Run()
    {
        using var calligraphy = Horizontal(BrushKind.Calligraphy);
        using var watercolor = Horizontal(BrushKind.Watercolor);
        using var marker = Horizontal(BrushKind.Marker);
        using var diagonal = Diagonal(BrushKind.Calligraphy);
        using var anti = Draw(BrushKind.Calligraphy, SKColors.Transparent, t => new(40 + t * 200, 76 - t * 56));
        var c = Cross(calligraphy); var w = Cross(watercolor); var m = Cross(marker);
        Console.WriteLine($"METRICS cross calligraphy {c} watercolor {w} marker {m}");
        Check(c.SoftEdge <= 3 && c.Peak == 255, "calligraphy has a crisp, fully opaque edge");
        Check(w.SoftEdge >= 6 && w.Peak < 230, "watercolor has a soft, translucent edge");
        Check(m.Peak < 200 && c.Peak > m.Peak, "marker stays translucent next to the opaque calligraphy nib");
        Check(Measure(diagonal).Covered > Measure(anti).Covered * 1.4, "calligraphy width depends on stroke direction");
    }
}
