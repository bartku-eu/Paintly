using SkiaSharp;
using Paintly.Input;

namespace Paintly.Brushes;

/// <summary>One stroke owns its paints, texture and sampler; no bitmap or paint allocation per move.</summary>
public sealed class BrushStroke : IDisposable
{
    private readonly SKCanvas canvas;
    private readonly BrushKind kind;
    private readonly float size;
    private readonly SKColor color;
    private readonly Random random;
    private readonly SKPaint paint = new() { IsAntialias = true };
    private SKBitmap? paper;
    private SKShader? shader;
    private readonly StrokePath path;
    private SKPoint inkPrevious;
    private SKPoint nibPrevious;
    private bool nibStarted;
    private readonly SKPath nibPath = new();
    private float inkWidth = .2f;
    private bool finished;

    public BrushStroke(SKCanvas canvas, BrushKind kind, SKPoint start, float size, SKColor color, float stabilization, int seed, float pressure = 1, float maxLag = float.PositiveInfinity)
    {
        this.canvas = canvas; this.kind = kind; this.color = color.WithAlpha(255);
        this.size = BrushCatalog.Get(kind).EffectiveSize(size);
        random = new Random(seed);
        inkPrevious = start;
        try
        {
            paint.Color = this.color;
            if (kind is BrushKind.Crayon or BrushKind.Pastel) CreatePaper();
            if (kind == BrushKind.Watercolor)
            {
                // Translucent wash: a pale centre and a darker wet rim where pigment gathers.
                shader = SKShader.CreateRadialGradient(new(0, 0), this.size / 2,
                    [this.color.WithAlpha(8), this.color.WithAlpha(12), this.color.WithAlpha(26), this.color.WithAlpha(0)],
                    [0, .6f, .92f, 1], SKShaderTileMode.Clamp);
                paint.Shader = shader;
            }
            if (kind == BrushKind.Airbrush)
            {
                shader = SKShader.CreateRadialGradient(new(0, 0), this.size / 2,
                    [this.color.WithAlpha(60), this.color.WithAlpha(34), this.color.WithAlpha(8), this.color.WithAlpha(0)],
                    [0, .4f, .75f, 1], SKShaderTileMode.Clamp);
            }
            path = new StrokePath(start, BrushCatalog.Get(kind).Spacing(this.size), stabilization, Stamp, pressure, maxLag);
        }
        catch { Dispose(); throw; }
    }

    private void CreatePaper()
    {
        paper = new SKBitmap(64, 64, SKColorType.Bgra8888, SKAlphaType.Premul);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            double grain = random.NextDouble();
            byte alpha = kind == BrushKind.Crayon
                ? (grain < .30 ? (byte)0 : (byte)255)
                : (grain < .16 ? (byte)0 : (byte)random.Next(45, 205));
            paper.SetPixel(x, y, color.WithAlpha(alpha));
        }
        // Shader coordinates stay in document space, so the paper does not slide with each dab.
        shader = SKShader.CreateBitmap(paper, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);
        paint.Shader = shader;
    }

    private void Stamp(SKPoint point, float distance, float pressure)
    {
        float factor = PointerPolicy.SizeFactor(pressure), radius = size / 2 * factor;
        switch (kind)
        {
            case BrushKind.Marker:
                canvas.Save();
                canvas.Translate(point.X, point.Y); canvas.RotateDegrees(-45);
                canvas.DrawOval(0, 0, radius, radius * .48f, paint);
                canvas.Restore(); break;
            case BrushKind.Calligraphy:
                // A flat, opaque nib at -45°: each step sweeps the nib between two positions,
                // so the width depends on direction. A 1 px overlap hides anti-aliasing seams.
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
            case BrushKind.Ink:
                var delta = point - inkPrevious;
                float step = SKPoint.Distance(point, inkPrevious);
                if (step > .0001f)
                {
                    // A flexible-pen feel without pretending that mouse input has pressure.
                    float downstroke = .5f + .5f * Math.Clamp(delta.Y / step, -1, 1);
                    float target = .12f + .88f * downstroke;
                    inkWidth += (target - inkWidth) * (1 - MathF.Exp(-step / Math.Max(1, size * .15f)));
                }
                float taper = .18f + .82f * Math.Min(1, distance / Math.Max(1, size));
                canvas.DrawCircle(point, Math.Max(.35f, radius * inkWidth * taper), paint);
                inkPrevious = point; break;
            case BrushKind.Airbrush:
                // A continuous soft deposit makes opacity visible even when zoomed out.
                // Fine particles keep the spray character instead of leaving a dotted hairline.
                paint.Shader = shader; paint.Color = SKColors.White;
                canvas.Save(); canvas.Translate(point.X, point.Y); canvas.Scale(factor);
                canvas.DrawCircle(0, 0, size / 2, paint); canvas.Restore();
                paint.Shader = null;
                int count = Math.Clamp((int)(size * .45f), 6, 48);
                for (int i = 0; i < count; i++)
                {
                    float angle = (float)random.NextDouble() * MathF.Tau;
                    float spread = radius * (float)(random.NextDouble() * random.NextDouble());
                    paint.Color = color.WithAlpha((byte)random.Next(25, 90));
                    canvas.DrawCircle(point.X + MathF.Cos(angle) * spread, point.Y + MathF.Sin(angle) * spread,
                        Math.Clamp(size / 60, .4f, 1.1f), paint);
                }
                break;
            case BrushKind.Pastel:
                paint.Color = SKColors.White.WithAlpha(65); canvas.DrawCircle(point, radius, paint);
                paint.Color = SKColors.White.WithAlpha(150); canvas.DrawCircle(point, radius * .79f, paint);
                break;
            case BrushKind.Watercolor:
                // Small size jitter keeps neighbouring dabs from forming a uniform smear.
                canvas.Save(); canvas.Translate(point.X, point.Y); canvas.Scale(factor * (.9f + .2f * (float)random.NextDouble()));
                canvas.DrawCircle(0, 0, size / 2, paint); canvas.Restore(); break;
            default:
                canvas.DrawCircle(point, radius, paint); break;
        }
    }

    public void Move(SKPoint point, float pressure = 1) { if (!finished) path.Move(point, pressure); }
    public void Finish(SKPoint point) { if (!finished) { path.Finish(point); finished = true; } }
    public void Pulse() { if (!finished && kind == BrushKind.Airbrush) Stamp(path.Position, 0, path.Pressure); }
    public void Dispose() { finished = true; paint.Dispose(); shader?.Dispose(); paper?.Dispose(); nibPath.Dispose(); }
}
