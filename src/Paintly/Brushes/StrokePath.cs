using SkiaSharp;

namespace Paintly.Brushes;

/// <summary>Distance-based sampling: neither smoothing nor paint density depends on mouse event rate.</summary>
public sealed class StrokePath
{
    private readonly Action<SKPoint, float> stamp;
    private readonly float spacing, smoothing;
    private SKPoint raw, filtered, output, lastStamp;
    private float rawRemaining = 1, dabRemaining, distance;
    private bool finished;

    public StrokePath(SKPoint start, float spacing, float stabilization, Action<SKPoint, float> stamp)
    {
        this.stamp = stamp;
        this.spacing = Math.Max(.1f, spacing);
        dabRemaining = this.spacing;
        float strength = Math.Clamp(stabilization, 0, 100) / 100;
        smoothing = strength == 0 ? 1 : 1 - MathF.Exp(-1 / (.25f + strength * strength * 18));
        raw = filtered = output = lastStamp = start;
        stamp(start, 0);
    }

    public SKPoint Position => filtered;
    private static SKPoint Scale(SKPoint point, float amount) => new(point.X * amount, point.Y * amount);
    public void Move(SKPoint point)
    {
        if (finished || !float.IsFinite(point.X) || !float.IsFinite(point.Y)) return;
        var from = raw;
        float length = SKPoint.Distance(from, point);
        if (length < .0001f) return;
        var direction = Scale(point - from, 1 / length);
        while (length >= rawRemaining)
        {
            from += Scale(direction, rawRemaining);
            length -= rawRemaining;
            filtered += Scale(from - filtered, smoothing);
            Deposit(filtered);
            rawRemaining = 1;
        }
        rawRemaining -= length;
        raw = point;
    }

    private void Deposit(SKPoint point)
    {
        var from = output;
        float length = SKPoint.Distance(from, point);
        if (length < .0001f) return;
        var direction = Scale(point - from, 1 / length);
        while (length >= dabRemaining)
        {
            from += Scale(direction, dabRemaining);
            length -= dabRemaining;
            distance += dabRemaining;
            stamp(from, distance); lastStamp = from;
            dabRemaining = spacing;
        }
        distance += length;
        dabRemaining -= length;
        output = point;
    }

    public void Finish(SKPoint point)
    {
        if (finished) return;
        Move(point);
        // Complete the short lagging tail to the actual release point, including subpixel moves.
        Deposit(point); filtered = point;
        if (SKPoint.Distance(lastStamp, point) > .01f) stamp(point, distance);
        finished = true;
    }
}
