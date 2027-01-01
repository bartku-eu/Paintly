using SkiaSharp;
using Paintly.Input;

namespace Paintly.Brushes;

/// <summary>One stroke owns its paints, texture and sampler; no bitmap or paint allocation per move.</summary>
public sealed class BrushStroke : IDisposable
{
    private readonly Func<SKCanvas> getCanvas;
    private readonly BrushKind kind;
    private readonly float size;
    private readonly SKColor color;
    private readonly string? special;
    private readonly Random random;
    private readonly SKPaint paint = new() { IsAntialias = true };
    private SKBitmap? paper;
    private SKShader? shader;
    private SKColorFilter? fixedTint;
    private readonly StrokePath path;
    private SKPoint inkPrevious;
    private SKPoint nibPrevious;
    private bool nibStarted;
    private readonly SKPath nibPath = new();
    private float inkWidth = .2f;
    private SKPoint oilPrevious, oilDir = new(1, 0);
    private float[]? oilBristles;
    private SKRect bounds;
    private bool finished;

    public SKRect Bounds => bounds;
    public SKPoint TipPosition => path.Position;
    public int StampCount => path.StampCount;

    public BrushStroke(SKCanvas canvas, BrushKind kind, SKPoint start, float size, SKColor color, float stabilization, int seed, float pressure = 1, float maxLag = float.PositiveInfinity, string? special = null)
        : this(() => canvas, kind, start, size, color, stabilization, seed, pressure, maxLag, special) { }

    public BrushStroke(Func<SKCanvas> getCanvas, BrushKind kind, SKPoint start, float size, SKColor color, float stabilization, int seed, float pressure = 1, float maxLag = float.PositiveInfinity, string? special = null)
    {
        this.getCanvas = getCanvas; this.kind = kind; this.color = color.WithAlpha(255);
        this.special = special is "gold" or "rainbow" ? special : null;
        this.size = BrushCatalog.Get(kind).EffectiveSize(size);
        random = new Random(seed);
        inkPrevious = start; oilPrevious = start;
        bounds = new SKRect(start.X - this.size * 1.5f - 4, start.Y - this.size * 1.5f - 4, start.X + this.size * 1.5f + 4, start.Y + this.size * 1.5f + 4);
        try
        {
            paint.Color = this.color;
            if (kind is BrushKind.OilBrush)
            {
                int count = Math.Clamp((int)MathF.Round(this.size / 2.5f), 4, 16);
                oilBristles = new float[count];
                for (int i = 0; i < count; i++) oilBristles[i] = (float)random.NextDouble();
            }
            if (kind is BrushKind.Pencil or BrushKind.Crayon or BrushKind.Pastel or BrushKind.Charcoal) CreatePaper();
            if (kind == BrushKind.Watercolor)
            {
                // Translucent wash: a pale centre and a darker wet rim where pigment gathers (tinted per stamp).
                shader = SKShader.CreateRadialGradient(new(0, 0), this.size / 2,
                    [SKColors.White.WithAlpha(8), SKColors.White.WithAlpha(12), SKColors.White.WithAlpha(26), SKColors.White.WithAlpha(0)],
                    [0, .6f, .92f, 1], SKShaderTileMode.Clamp);
                paint.Shader = shader;
            }
            if (kind == BrushKind.Airbrush)
            {
                shader = SKShader.CreateRadialGradient(new(0, 0), this.size / 2,
                    [SKColors.White.WithAlpha(60), SKColors.White.WithAlpha(34), SKColors.White.WithAlpha(8), SKColors.White.WithAlpha(0)],
                    [0, .4f, .75f, 1], SKShaderTileMode.Clamp);
            }
            if (this.special is null && (kind is BrushKind.Pencil or BrushKind.Crayon or BrushKind.Pastel or BrushKind.Charcoal or BrushKind.Watercolor or BrushKind.Airbrush))
                fixedTint = SKColorFilter.CreateBlendMode(this.color.WithAlpha(255), SKBlendMode.Modulate);
            path = new StrokePath(start, BrushCatalog.Get(kind).Spacing(this.size), stabilization, Stamp, pressure, maxLag);
        }
        catch { Dispose(); throw; }
    }

    private static float Coarse(float[] grid, int cells, int x, int y)
    {
        float gx = x * cells / 64f, gy = y * cells / 64f;
        int x0 = (int)gx, y0 = (int)gy, x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
        float fx = gx - x0, fy = gy - y0;
        float a = grid[y0 * cells + x0] * (1 - fx) + grid[y0 * cells + x1] * fx;
        float b = grid[y1 * cells + x0] * (1 - fx) + grid[y1 * cells + x1] * fx;
        return a * (1 - fy) + b * fy;
    }

    private void CreatePaper()
    {
        // White alpha masks; the paint's colour filter tints them per stamp (solid colour or special gradient).
        paper = new SKBitmap(64, 64, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (kind == BrushKind.Pencil)
        {
            int cells = 10; var clumps = new float[cells * cells];
            for (int i = 0; i < clumps.Length; i++) clumps[i] = (float)random.NextDouble();
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float clump = Coarse(clumps, cells, x, y), grain = (float)random.NextDouble();
                float v = clump * .35f + grain * .65f;
                byte alpha = v < .22f ? (byte)(v < .12f ? 10 : 48) : (byte)Math.Clamp(195 + v * 60, 0, 255);
                paper.SetPixel(x, y, SKColors.White.WithAlpha(alpha));
            }
        }
        else if (kind == BrushKind.Crayon)
        {
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                double grain = random.NextDouble();
                byte alpha = grain < .38 ? (byte)0 : grain < .5 ? (byte)130 : (byte)255;
                paper.SetPixel(x, y, SKColors.White.WithAlpha(alpha));
            }
        }
        else if (kind == BrushKind.Pastel)
        {
            int cells = 8; var clumps = new float[cells * cells];
            for (int i = 0; i < clumps.Length; i++) clumps[i] = (float)random.NextDouble();
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float clump = Coarse(clumps, cells, x, y), grain = (float)random.NextDouble();
                float v = clump * .7f + grain * .3f;
                byte alpha = v < .2f ? (byte)0 : (byte)Math.Clamp(95 + v * 160, 0, 255);
                paper.SetPixel(x, y, SKColors.White.WithAlpha(alpha));
            }
        }
        else
        {
            int cells = 6; var clumps = new float[cells * cells];
            for (int i = 0; i < clumps.Length; i++) clumps[i] = (float)random.NextDouble();
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float clump = Coarse(clumps, cells, x, y), grain = (float)random.NextDouble();
                float v = clump * .65f + grain * .35f;
                byte alpha = v < .42f ? (byte)0 : (byte)Math.Clamp(70 + v * 185, 0, 255);
                paper.SetPixel(x, y, SKColors.White.WithAlpha(alpha));
            }
        }
        shader = SKShader.CreateBitmap(paper, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);
        paint.Shader = shader;
    }

    private SKColor InkAt(SKPoint point, float distance)
    {
        if (special == "rainbow")
        {
            float hue = (distance * .85f + point.X * .12f + point.Y * .12f) % 360f;
            return SKColor.FromHsv(hue < 0 ? hue + 360 : hue, 86f, 100f);
        }
        if (special == "gold")
        {
            float v = 84f + 9f * MathF.Sin(distance * .055f + point.X * .015f);
            return SKColor.FromHsv(45f, 72f, Math.Clamp(v, 70f, 96f));
        }
        return color;
    }

    private void Stamp(SKPoint point, float distance, float pressure)
    {
        var canvas = getCanvas();
        float factor = PointerPolicy.SizeFactor(pressure), radius = size / 2 * factor;
        float margin = radius * 1.7f + 4;
        bounds = SKRect.Union(bounds, new SKRect(point.X - margin, point.Y - margin, point.X + margin, point.Y + margin));
        var ink = InkAt(point, distance);
        bool textured = kind is BrushKind.Pencil or BrushKind.Crayon or BrushKind.Pastel or BrushKind.Charcoal or BrushKind.Watercolor or BrushKind.Airbrush;
        SKColorFilter? tempTint = null;
        try
        {
            if (textured)
            {
                paint.Shader = shader; paint.Color = SKColors.White;
                paint.ColorFilter = special is null ? fixedTint : (tempTint = SKColorFilter.CreateBlendMode(ink.WithAlpha(255), SKBlendMode.Modulate));
            }
            else { paint.Shader = null; paint.ColorFilter = null; paint.Color = ink; }

            switch (kind)
            {
                case BrushKind.Pencil:
                    paint.Color = SKColors.White.WithAlpha(150); canvas.DrawCircle(point, radius, paint);
                    paint.Color = SKColors.White.WithAlpha(235); canvas.DrawCircle(point, radius * .78f, paint);
                    break;
                case BrushKind.Marker:
                    canvas.Save();
                    canvas.Translate(point.X, point.Y); canvas.RotateDegrees(-45);
                    canvas.DrawOval(0, 0, radius, radius * .48f, paint);
                    canvas.Restore(); break;
                case BrushKind.Calligraphy:
                    var nib = new SKPoint(MathF.Cos(-MathF.PI / 4) * radius, MathF.Sin(-MathF.PI / 4) * radius);
                    if (!nibStarted || SKPoint.Distance(point, nibPrevious) < .5f)
                    {
                        if (!nibStarted) { nibPrevious = point; nibStarted = true; }
                        canvas.Save(); canvas.Translate(point.X, point.Y); canvas.RotateDegrees(-45);
                        canvas.DrawOval(0, 0, radius, radius * .16f, paint);
                        canvas.Restore();
                        break;
                    }
                    float run = SKPoint.Distance(point, nibPrevious);
                    var from = new SKPoint(nibPrevious.X - (point.X - nibPrevious.X) / run, nibPrevious.Y - (point.Y - nibPrevious.Y) / run);
                    nibPath.Reset();
                    nibPath.MoveTo(from + nib); nibPath.LineTo(point + nib); nibPath.LineTo(point - nib); nibPath.LineTo(from - nib); nibPath.Close();
                    canvas.DrawPath(nibPath, paint);
                    nibPrevious = point; break;
                case BrushKind.FountainPen:
                    var delta = point - inkPrevious;
                    float step = SKPoint.Distance(point, inkPrevious);
                    if (step > .0001f)
                    {
                        float downstroke = .5f + .5f * Math.Clamp(delta.Y / step, -1, 1);
                        float target = (.12f + .88f * downstroke) * (.45f + .55f * factor);
                        inkWidth += (target - inkWidth) * (1 - MathF.Exp(-step / Math.Max(1, size * .12f)));
                    }
                    float taper = .14f + .86f * Math.Min(1, distance / Math.Max(1, size * .9f));
                    canvas.DrawCircle(point, Math.Max(.35f, radius * inkWidth * taper), paint);
                    inkPrevious = point; break;
                case BrushKind.Airbrush:
                    paint.Shader = shader; paint.Color = SKColors.White;
                    canvas.Save(); canvas.Translate(point.X, point.Y); canvas.Scale(factor);
                    canvas.DrawCircle(0, 0, size / 2, paint); canvas.Restore();
                    paint.Shader = null; paint.ColorFilter = null;
                    int count = Math.Clamp((int)(size * .3f), 4, 24);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = (float)random.NextDouble() * MathF.Tau;
                        float spread = radius * (float)(random.NextDouble() * random.NextDouble());
                        paint.Color = ink.WithAlpha((byte)random.Next(25, 90));
                        canvas.DrawCircle(point.X + MathF.Cos(angle) * spread, point.Y + MathF.Sin(angle) * spread,
                            Math.Clamp(size / 60, .4f, 1.1f), paint);
                    }
                    break;
                case BrushKind.Pastel:
                    paint.Color = SKColors.White.WithAlpha(85); canvas.DrawCircle(point, radius * 1.2f, paint);
                    paint.Color = SKColors.White.WithAlpha(150); canvas.DrawCircle(point, radius, paint);
                    paint.Color = SKColors.White.WithAlpha(215); canvas.DrawCircle(point, radius * .7f, paint);
                    break;
                case BrushKind.Charcoal:
                    paint.Color = SKColors.White.WithAlpha(155); canvas.DrawCircle(point, radius, paint);
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = (float)random.NextDouble() * MathF.Tau;
                        float offset = radius * (float)(.25 + .45 * random.NextDouble());
                        paint.Color = SKColors.White.WithAlpha((byte)random.Next(55, 140));
                        canvas.DrawCircle(point.X + MathF.Cos(angle) * offset, point.Y + MathF.Sin(angle) * offset, radius * .42f, paint);
                    }
                    break;
                case BrushKind.OilBrush:
                    float travel = SKPoint.Distance(point, oilPrevious);
                    if (travel > .0001f) { oilDir = new SKPoint((point.X - oilPrevious.X) / travel, (point.Y - oilPrevious.Y) / travel); oilPrevious = point; }
                    var normal = new SKPoint(-oilDir.Y, oilDir.X);
                    int bristles = oilBristles?.Length ?? 1;
                    float footprint = size * factor;
                    for (int i = 0; i < bristles; i++)
                    {
                        float t = bristles == 1 ? 0 : i / (float)(bristles - 1) - .5f;
                        float along = (oilBristles![i] - .5f) * footprint * .06f;
                        float across = t * footprint * .92f;
                        paint.Color = ink.WithAlpha((byte)(150 + 105 * oilBristles[i]));
                        canvas.DrawCircle(point.X + normal.X * across + oilDir.X * along, point.Y + normal.Y * across + oilDir.Y * along,
                            Math.Max(.55f, footprint / bristles * .62f), paint);
                    }
                    break;
                case BrushKind.Watercolor:
                    canvas.Save(); canvas.Translate(point.X, point.Y); canvas.Scale(factor * (.9f + .2f * (float)random.NextDouble()));
                    canvas.DrawCircle(0, 0, size / 2, paint); canvas.Restore(); break;
                default:
                    canvas.DrawCircle(point, radius, paint); break;
            }
            if (special == "gold")
            {
                paint.Shader = null; paint.ColorFilter = null;
                int sparks = 1 + random.Next(2);
                for (int i = 0; i < sparks; i++)
                {
                    float angle = (float)random.NextDouble() * MathF.Tau;
                    float offset = radius * (float)(.15 + .95 * random.NextDouble());
                    paint.Color = new SKColor(255, 250, 215, (byte)random.Next(170, 256));
                    canvas.DrawCircle(point.X + MathF.Cos(angle) * offset, point.Y + MathF.Sin(angle) * offset, Math.Clamp(size * .045f, .6f, 1.5f), paint);
                }
            }
        }
        finally { tempTint?.Dispose(); }
    }

    public void Move(SKPoint point, float pressure = 1) { if (!finished) path.Move(point, pressure); }
    public void Finish(SKPoint point) { if (!finished) { path.Finish(point); finished = true; } }
    public void Pulse() { if (!finished && kind == BrushKind.Airbrush) Stamp(path.Position, 0, path.Pressure); }
    public void Dispose() { finished = true; paint.Dispose(); fixedTint?.Dispose(); shader?.Dispose(); paper?.Dispose(); nibPath.Dispose(); }
}
