using Paintly.Drawing;
using SkiaSharp;
namespace Paintly.Tools;
/// <summary>Classic brush also exposes the engine-facing stroke API for non-UI clients.</summary>
public sealed class ClassicBrush : BrushTool
{
    public void Begin(RasterDocument document,SKPoint point,float size,SKColor color,byte opacity) => document.Begin(point,size,color,opacity);
    public void Move(RasterDocument document,SKPoint point) => document.Move(point);
    public bool End(RasterDocument document) => document.Commit();
    public void Cancel(RasterDocument document) => document.Cancel();
}
