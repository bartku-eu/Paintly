using Paintly.Models;
using SkiaSharp;
namespace Paintly.Views;
/// <summary>Tool cursor artwork generated from the same vector glyph as the tool rail.</summary>
public static class CursorArtwork
{
    public static SKBitmap Render(ToolDescriptor tool, out SKPointI hotspot)
    {
        var bitmap = new SKBitmap(40, 40);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        using var geometry = SKPath.ParseSvgPathData(tool.Path);
        var bounds = geometry.Bounds;
        float width = Math.Max(1, bounds.Width), height = Math.Max(1, bounds.Height);
        float scale = Math.Min(32f / width, 32f / height);
        float tx = (40 - width * scale) / 2 - bounds.Left * scale;
        float ty = (40 - height * scale) / 2 - bounds.Top * scale;
        canvas.Save();
        canvas.Translate(tx, ty);
        canvas.Scale(scale);
        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        paint.Color = SKColors.White; paint.StrokeWidth = 3.4f / scale;
        canvas.DrawPath(geometry, paint);
        paint.Color = SKColors.Black; paint.StrokeWidth = 1.4f / scale;
        canvas.DrawPath(geometry, paint);
        canvas.Restore();
        // Hotspot: an opaque spot near the bottom-left of the glyph (the working tip for most tools).
        hotspot = new SKPointI(20, 20);
        double best = double.MaxValue;
        for (int y = 0; y < 40; y++) for (int x = 0; x < 40; x++)
        {
            if (bitmap.GetPixel(x, y).Alpha < 180) continue;
            double d = (x - 8) * (x - 8) + (y - 32) * (y - 32);
            if (d < best) { best = d; hotspot = new SKPointI(x, y); }
        }
        return bitmap;
    }
}
