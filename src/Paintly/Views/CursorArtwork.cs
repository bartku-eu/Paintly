using Paintly.Models;
using SkiaSharp;
namespace Paintly.Views;
/// <summary>Native cursor artwork and its semantic action point, in bitmap pixels.</summary>
public static class CursorArtwork
{
    public static SKBitmap Render(ToolDescriptor tool,out SKPointI hotspot)
    {
        string path=tool.Path;
        bool pencil=tool.Name=="Ołówek";
        hotspot=new(12,12);
        switch(tool.Name)
        {
            case "Ołówek": path="M3,29 L6,20 22,4 28,10 12,26 Z M6,20 L12,26"; hotspot=new(3,29); break;
            case "Pisak": path="M3,29 C9,29 14,25 12,20 C7,18 5,23 3,29 Z M12,20 L9,17 23,3 28,8 Z"; hotspot=new(3,29); break;
            case "Akwarela": path="M3,29 C9,29 14,25 12,20 C7,18 5,23 3,29 Z M12,20 L9,17 23,3 28,8 Z"; hotspot=new(3,29); break;
            case "Pióro wieczne":
            case "Kaligrafia": path="M3,29 L9,14 22,3 30,11 18,24 Z M3,29 L17,15 M12,12 L22,22"; hotspot=new(3,29); break;
            case "Zakreślacz": path="M3,28 L6,20 22,4 30,12 14,28 Z M6,20 L14,28 M3,28 L9,28"; hotspot=new(3,28); break;
            case "Węgiel": path="M4,25 L10,8 24,5 31,15 22,29 Z M10,12 L22,23"; hotspot=new(4,25); break;
            case "Pędzel olejny": path="M3,29 C9,29 14,25 12,20 C7,18 5,23 3,29 Z M12,20 L9,17 23,3 28,8 Z M6,24 L10,20"; hotspot=new(3,29); break;
            case "Kredka": path="M3,29 L6,20 22,4 28,10 12,26 Z M6,20 L12,26 M10,16 L17,23"; hotspot=new(3,29); break;
            case "Pastel": path="M3,25 L22,6 30,14 11,33 Z M3,25 L11,33 M18,10 L26,18"; hotspot=new(3,25); break;
            case "Aerograf": path="M3,27 L9,22 16,15 23,22 15,30 9,22 M16,15 L26,5 32,11 23,22 M3,27 L6,28"; hotspot=new(3,27); break;
            case "Pipeta": path="M3,29 L5,23 21,7 25,11 9,27 Z M19,3 L29,13 M21,2 L30,11"; hotspot=new(3,29); break;
            case "Wiadro": path="M3,14 L14,3 26,15 15,26 Z M3,14 L26,15 30,20 M9,8 C5,1 20,1 20,9 M30,22 C29,25 26,26 26,28 A4,4 0 0 0 34,28 C34,26 31,25 30,22 Z"; hotspot=new(30,32); break;
            case "Gumka": path="M3,22 L18,7 30,19 15,34 Z M10,15 L22,27"; hotspot=new(9,28); break;
            case "Tekst": path="M5,5 L5,29 M1,5 L9,5 M1,29 L9,29"; hotspot=new(5,29); break;
            case "Figury": path="M4,4 L29,4 29,29 4,29 Z"; hotspot=new(4,4); break;
            case "Zaznaczanie": path="M3,9 L3,3 9,3 M20,3 L27,3 27,9 M27,20 L27,27 20,27 M9,27 L3,27 3,20"; hotspot=new(3,3); break;
            case "Kadrowanie": path="M7,2 L7,25 31,25 M2,7 L25,7 25,31"; hotspot=new(7,7); break;
            case "Przesuwanie": path="M16,2 L16,30 M2,16 L30,16 M11,7 L16,2 21,7 M11,25 L16,30 21,25 M7,11 L2,16 7,21 M25,11 L30,16 25,21"; hotspot=new(16,16); break;
        }
        var bitmap=new SKBitmap(40,40);
        using var canvas=new SKCanvas(bitmap); canvas.Clear(SKColors.Transparent);
        using var geometry=SKPath.ParseSvgPathData(path);
        using var paint=new SKPaint { IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeCap=SKStrokeCap.Round,StrokeJoin=SKStrokeJoin.Round,Color=SKColors.White,StrokeWidth=3.5f };
        canvas.DrawPath(geometry,paint);
        paint.Color=SKColors.Black; paint.StrokeWidth=1.4f; canvas.DrawPath(geometry,paint);
        if(pencil)
        {
            using var graphite=SKPath.ParseSvgPathData("M3,29 L5,23 9,27 Z");
            paint.Style=SKPaintStyle.Fill; canvas.DrawPath(graphite,paint);
        }
        return bitmap;
    }
}
