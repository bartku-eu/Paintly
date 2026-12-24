namespace Paintly.Input;

/// <summary>Input decisions independent of controls and digitizer hardware.</summary>
public sealed class PointerPolicy
{
    public const long PenQuietMilliseconds = 320;
    private long lastPen = long.MinValue;
    public bool PenDown { get; private set; }
    public void PenSeen(long now, bool down) { lastPen = now; PenDown = down; }
    public bool SuppressTouch(long now, bool palmProtection, double contactWidth = 0, double contactHeight = 0)
        => PenDown || palmProtection && (lastPen != long.MinValue && now - lastPen < PenQuietMilliseconds
            || Math.Max(contactWidth, contactHeight) >= 36);
    public void ReleasePen(long now) => PenSeen(now, false);
    public static float Pressure(float reported, bool pen, bool enabled, float previous = 1)
        => !pen || !enabled ? 1 : float.IsFinite(reported) && reported > 0 ? Math.Clamp(reported, .01f, 1) : previous;
    public static float SizeFactor(float pressure) => .15f + .85f * MathF.Sqrt(Math.Clamp(pressure, 0, 1));
}
