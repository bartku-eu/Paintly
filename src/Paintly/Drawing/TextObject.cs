using SkiaSharp;

namespace Paintly.Drawing;

/// <summary>Editable vector text box stored in the document above the raster layer.</summary>
public sealed class TextObject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Text { get; set; } = "";
    /// <summary>Outer box (including padding) position and size in document pixels.</summary>
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 240;
    public float Height { get; set; } = 46;
    public string FontFamily { get; set; } = "Segoe UI";
    public float FontSize { get; set; } = 36;
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public SKColor Color { get; set; } = SKColors.Blue;
    public byte Opacity { get; set; } = 255;

    public TextObject Clone() => (TextObject)MemberwiseClone();
}

public static class TextBoxLayout
{
    public const float Padding = 6f;
    public const float MinWidth = 32f;
    public const float MinHeight = 20f;

    private static SKFont CreateFont(TextObject t, out SKTypeface face)
    {
        face = SKTypeface.FromFamilyName(t.FontFamily, t.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal,
            SKFontStyleWidth.Normal, t.Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        return new SKFont(face, t.FontSize);
    }

    public static float LineHeight(SKFont font, TextObject t) => MathF.Max(t.FontSize * 1.25f, font.Metrics.Descent - font.Metrics.Ascent);

    private static IEnumerable<string> WrapParagraph(string paragraph, SKFont font, float width)
    {
        if (paragraph.Length == 0) { yield return ""; yield break; }
        var line = new System.Text.StringBuilder();
        foreach (var word in paragraph.Split(' '))
        {
            var candidate = line.Length == 0 ? word : line + " " + word;
            if (font.MeasureText(candidate) <= width) { line.Clear().Append(candidate); continue; }
            if (line.Length > 0) { yield return line.ToString(); line.Clear(); }
            if (font.MeasureText(word) <= width) { line.Append(word); continue; }
            var part = new System.Text.StringBuilder();
            foreach (var ch in word)
            {
                if (part.Length > 0 && font.MeasureText(part.ToString() + ch) > width) { yield return part.ToString(); part.Clear(); }
                part.Append(ch);
            }
            line.Append(part);
            if (line.Length > 0) { yield return line.ToString(); line.Clear(); }
        }
        if (line.Length > 0) yield return line.ToString();
    }

    public static List<string> Lines(TextObject t)
    {
        using var face = SKTypeface.FromFamilyName(t.FontFamily, t.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, t.Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        using var font = new SKFont(face, t.FontSize);
        float width = MathF.Max(8f, t.Width - 2 * Padding);
        var lines = new List<string>();
        foreach (var paragraph in (t.Text ?? "").Replace("\r", "").Split('\n')) lines.AddRange(WrapParagraph(paragraph, font, width));
        if (lines.Count == 0) lines.Add("");
        return lines;
    }

    public static float AutoHeight(TextObject t)
    {
        using var face = SKTypeface.FromFamilyName(t.FontFamily, t.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, t.Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        using var font = new SKFont(face, t.FontSize);
        var lines = Lines(t);
        return Padding * 2 + Math.Max(1, lines.Count) * LineHeight(font, t);
    }

    /// <summary>Effective outer box; grows height with wrapped text.</summary>
    public static SKRect Bounds(TextObject t)
    {
        float height = MathF.Max(t.Height, AutoHeight(t));
        return new SKRect(t.X, t.Y, t.X + MathF.Max(MinWidth, t.Width), t.Y + MathF.Max(MinHeight, height));
    }

    public static SKRect TextArea(TextObject t) => SKRect.Inflate(Bounds(t), -Padding, -Padding);

    public static void Draw(SKCanvas canvas, TextObject t)
    {
        if (string.IsNullOrEmpty(t.Text)) return;
        using var face = SKTypeface.FromFamilyName(t.FontFamily, t.Bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, t.Italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        using var font = new SKFont(face, t.FontSize);
        using var paint = new SKPaint { IsAntialias = true, Color = t.Color.WithAlpha(t.Opacity) };
        var lines = Lines(t);
        float lineHeight = LineHeight(font, t);
        float baseline = t.Y + Padding - font.Metrics.Ascent;
        foreach (var line in lines)
        {
            if (line.Length > 0) canvas.DrawText(line, t.X + Padding, baseline, SKTextAlign.Left, font, paint);
            baseline += lineHeight;
        }
    }
}
