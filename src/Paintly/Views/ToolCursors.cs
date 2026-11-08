using Avalonia;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Paintly.Models;
using SkiaSharp;
namespace Paintly.Views;
/// <summary>Each cursor uses the actual tip, lip or working edge as its hotspot.</summary>
internal static class ToolCursors
{
    private static readonly Dictionary<string,Cursor> cache=new();
    private static Cursor? hidden;
    public static Cursor Hidden => hidden ??= new Cursor(StandardCursorType.None);
    public static Cursor Get(ToolDescriptor tool)
    {
        if(cache.TryGetValue(tool.Name,out var cursor)) return cursor;
        using var bitmap=CursorArtwork.Render(tool,out var hotspot);
        using var image=SKImage.FromBitmap(bitmap); using var data=image.Encode(SKEncodedImageFormat.Png,100); using var stream=data.AsStream();
        using var native=new Bitmap(stream);
        cursor=new Cursor(native,new PixelPoint(hotspot.X,hotspot.Y)); cache.Add(tool.Name,cursor); return cursor;
    }
}
