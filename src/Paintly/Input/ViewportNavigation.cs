using Avalonia;

namespace Paintly.Input;

/// <summary>Gesture anchor in document pixels; pointer positions are in viewport DIP.</summary>
public sealed class ViewportNavigation
{
    private double initialZoom, initialDistance;
    public Point DocumentAnchor { get; private set; }
    public void Begin(Point center, double distance, double zoom, Point surfaceOrigin)
    {
        initialZoom = zoom; initialDistance = distance;
        DocumentAnchor = new((center.X - surfaceOrigin.X) * 100 / zoom, (center.Y - surfaceOrigin.Y) * 100 / zoom);
    }
    public double Zoom(double distance) => Math.Clamp(initialDistance >= 12 ? initialZoom * distance / initialDistance : initialZoom, 10, 150);
    public Vector OffsetDelta(Point surfaceOrigin, Point center, double zoom)
        => new(surfaceOrigin.X + DocumentAnchor.X * zoom / 100 - center.X,
            surfaceOrigin.Y + DocumentAnchor.Y * zoom / 100 - center.Y);
}
