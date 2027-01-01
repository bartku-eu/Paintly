using SkiaSharp;

namespace Paintly.Brushes;

/// <summary>Distance-based sampling: neither smoothing nor paint density depends on mouse event rate.</summary>
public sealed class StrokePath
{
    private readonly Action<SKPoint, float, float> stamp;
    private readonly float spacing, smoothing, maxLag;
    private SKPoint raw, filtered, output, lastStamp, lastMoveDirection;
    private float rawRemaining = 1, dabRemaining, distance;
    private float rawPressure, filteredPressure, outputPressure;
    private float directionRun = 2;
    private bool limitLag = true, moved, finished;

    public StrokePath(SKPoint start, float spacing, float stabilization, Action<SKPoint, float> stamp)
        : this(start, spacing, stabilization, (point, distance, _) => stamp(point, distance), 1) { }

    public StrokePath(SKPoint start, float spacing, float stabilization, Action<SKPoint, float, float> stamp,
        float pressure = 1, float maxLag = float.PositiveInfinity)
    {
        this.stamp = stamp;
        this.spacing = Math.Max(.1f, spacing);
        dabRemaining = this.spacing;
        this.maxLag = float.IsFinite(maxLag) && maxLag > 0 ? maxLag : float.PositiveInfinity;
        float strength = Math.Clamp(stabilization, 0, 100) / 100;
        smoothing = strength == 0 ? 1 : 1 - MathF.Exp(-1 / (.25f + strength * strength * 18));
        raw = filtered = output = lastStamp = start;
        rawPressure = filteredPressure = outputPressure = Math.Clamp(pressure, 0, 1);
        stamp(start, 0, rawPressure);
        StampCount = 1;
    }

    public SKPoint Position => filtered;
    public float Pressure => filteredPressure;
    public int StampCount { get; private set; }
    /// <summary>Distance between the newest raw sample and the smoothed pen tip.</summary>
    public float VisualLag => SKPoint.Distance(raw, filtered);
    private static SKPoint Scale(SKPoint point, float amount) => new(point.X * amount, point.Y * amount);
    public void Move(SKPoint point, float pressure = 1)
    {
        if (finished || !float.IsFinite(point.X) || !float.IsFinite(point.Y)) return;
        var from = raw;
        float length = SKPoint.Distance(from, point);
        pressure = float.IsFinite(pressure) ? Math.Clamp(pressure, 0, 1) : rawPressure;
        if (length < .0001f) { rawPressure = filteredPressure = pressure; return; }
        float total = length, initialPressure = rawPressure;
        var direction = Scale(point - from, 1 / length);
        // A real stroke keeps moving in one direction; hand jitter reverses it. Heavy smoothing is
        // valuable for the latter and harmful for the former, so the lag bound only engages when
        // the pointer has moved consistently for a few samples.
        bool consistent = lastMoveDirection != default && direction.X * lastMoveDirection.X + direction.Y * lastMoveDirection.Y > .5f;
        directionRun = consistent ? directionRun + 1 : 1;
        lastMoveDirection = direction;
        limitLag = !moved || directionRun >= 2;
        moved = true;
        while (length >= rawRemaining)
        {
            from += Scale(direction, rawRemaining);
            length -= rawRemaining;
            filtered += Scale(from - filtered, smoothing);
            LimitLag(from);
            float sampledPressure = initialPressure + (pressure - initialPressure) * (1 - length / total);
            filteredPressure += (sampledPressure - filteredPressure) * smoothing;
            Deposit(filtered, filteredPressure);
            rawRemaining = 1;
        }
        rawRemaining -= length;
        raw = point;
        rawPressure = pressure;
    }

    /// <summary>
    /// Stabilization still removes tremor, but the drawn tip may never trail the raw sample by more
    /// than <see cref="maxLag"/>. Without this bound the low-pass lag grows with speed and the ink
    /// visibly follows the pen instead of staying under its tip.
    /// </summary>
    private void LimitLag(SKPoint target)
    {
        if (!limitLag || float.IsPositiveInfinity(maxLag)) return;
        var lag = filtered - target;
        float distance = SKPoint.Distance(filtered, target);
        if (distance > maxLag) filtered = target + Scale(lag, maxLag / distance);
    }

    private void Deposit(SKPoint point, float pressure)
    {
        var from = output;
        float length = SKPoint.Distance(from, point);
        if (length < .0001f) return;
        float total = length, initialPressure = outputPressure;
        var direction = Scale(point - from, 1 / length);
        while (length >= dabRemaining)
        {
            from += Scale(direction, dabRemaining);
            length -= dabRemaining;
            distance += dabRemaining;
            stamp(from, distance, initialPressure + (pressure - initialPressure) * (1 - length / total)); lastStamp = from; StampCount++;
            dabRemaining = spacing;
        }
        distance += length;
        dabRemaining -= length;
        output = point;
        outputPressure = pressure;
    }

    public void Finish(SKPoint point)
    {
        if (finished) return;
        Move(point, rawPressure);
        // Complete the short lagging tail to the actual release point, including subpixel moves.
        Deposit(point, rawPressure); filtered = point; filteredPressure = rawPressure;
        if (SKPoint.Distance(lastStamp, point) > .01f) { stamp(point, distance, rawPressure); StampCount++; }
        finished = true;
    }
}
