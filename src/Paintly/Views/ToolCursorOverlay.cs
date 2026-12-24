using System.Collections.Concurrent;
using Avalonia;
using Paintly.Brushes;
using Paintly.Tools;
using SkiaSharp;

namespace Paintly.Views;

public enum ToolCursorShape { BrushRing, Crosshair, None }

/// <summary>Screen-space layout of the GIMP-style pointer: outline around the exact drawing point plus a tiny tool icon.</summary>
public readonly record struct ToolCursorLayout(ToolCursorShape Shape, SKPoint Center, float Radius, SKRect IconRect, float EffectiveSize);

/// <summary>Draws the custom pointer overlay: brush circle with centre dot or crosshair, with a small tool glyph bottom-right.</summary>
public static class ToolCursorOverlay
{
    private static readonly ConcurrentDictionary<string, SKPath> PathCache = new();

    public static ToolCursorLayout Compute(Rect bounds, int imageWidth, int imageHeight, SKPoint docPoint, ToolOptions options, string toolName)
    {
        float scale = imageWidth > 0 ? (float)(bounds.Width / imageWidth) : 1f;
        float cx = (float)bounds.X + docPoint.X * scale, cy = (float)bounds.Y + docPoint.Y * scale;
        if (toolName is "Tekst" or "Kursor")
            return new ToolCursorLayout(ToolCursorShape.None, new SKPoint(cx, cy), 0, SKRect.Empty, 0);
        var preset = BrushCatalog.Find(toolName);
        bool brush = toolName == "Gumka" || preset is not null;
        float effective = preset is not null ? preset.EffectiveSize(options.Size) : options.Size;
        float radius = Math.Max(3f, effective / 2f * scale);
        float offset = Math.Max(radius, 8f) + 3f;
        var icon = new SKRect(cx + offset, cy + offset, cx + offset + 16, cy + offset + 16);
        return new ToolCursorLayout(brush ? ToolCursorShape.BrushRing : ToolCursorShape.Crosshair, new SKPoint(cx, cy), radius, icon, effective * scale);
    }

    public static void Draw(SKCanvas canvas, ToolCursorLayout layout, string? iconPath)
    {
        if (layout.Shape == ToolCursorShape.None) return;
        using var stroke = new SKPaint { Style = SKPaintStyle.Stroke, IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        using var fill = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true };
        var center = layout.Center;
        if (layout.Shape == ToolCursorShape.BrushRing)
        {
            stroke.Color = new SKColor(12, 18, 24, 225); stroke.StrokeWidth = 2.6f; canvas.DrawCircle(center, layout.Radius, stroke);
            stroke.Color = SKColors.White; stroke.StrokeWidth = 1.2f; canvas.DrawCircle(center, layout.Radius, stroke);
        }
        else
        {
            const float gap = 2.5f, arm = 7f;
            foreach (var (ax, ay) in new[] { (-1f, 0f), (1f, 0f), (0f, -1f), (0f, 1f) })
                foreach (var pass in new[] { (new SKColor(12, 18, 24, 225), 2.6f), (SKColors.White, 1.2f) })
                {
                    stroke.Color = pass.Item1; stroke.StrokeWidth = pass.Item2;
                    canvas.DrawLine(center.X + ax * gap, center.Y + ay * gap, center.X + ax * arm, center.Y + ay * arm, stroke);
                }
        }
        // Exact action point: a crisp dot in the middle of the ring or crosshair.
        fill.Color = new SKColor(12, 18, 24, 230); canvas.DrawCircle(center, 2.7f, fill);
        fill.Color = SKColors.White; canvas.DrawCircle(center, 1.5f, fill);

        if (!string.IsNullOrWhiteSpace(iconPath) && !layout.IconRect.IsEmpty)
        {
            var path = PathCache.GetOrAdd(iconPath, static data => SKPath.ParseSvgPathData(data));
            var b = path.Bounds;
            float w = Math.Max(.5f, b.Width), h = Math.Max(.5f, b.Height);
            float scale = 14f / Math.Max(w, h);
            float tx = layout.IconRect.Left + 1f + (14f - w * scale) / 2f - b.Left * scale;
            float ty = layout.IconRect.Top + 1f + (14f - h * scale) / 2f - b.Top * scale;
            canvas.Save();
            try
            {
                canvas.Translate(tx, ty); canvas.Scale(scale);
                stroke.Color = new SKColor(12, 18, 24, 230); stroke.StrokeWidth = 3.2f / scale; canvas.DrawPath(path, stroke);
                stroke.Color = SKColors.White; stroke.StrokeWidth = 1.5f / scale; canvas.DrawPath(path, stroke);
            }
            finally { canvas.Restore(); }
        }
    }
}
