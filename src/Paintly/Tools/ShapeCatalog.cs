namespace Paintly.Tools;
public sealed record ShapeDefinition(ShapeKind Kind,string Name,string IconPath);
/// <summary>One ordered catalogue for the picker, view model and scalable shape geometry.</summary>
public static class ShapeCatalog
{
    public static IReadOnlyList<ShapeDefinition> Items { get; } = new ShapeDefinition[]
    {
        new(ShapeKind.Line,"Linia","M3,21 L21,3"),
        new(ShapeKind.Curve,"Krzywa","M3,20 Q7,1 21,7"),
        new(ShapeKind.Rectangle,"Prostokąt","M3,4 L21,4 21,20 3,20 Z"),
        new(ShapeKind.RoundedRectangle,"Zaokrąglony prostokąt","M7,3 L17,3 Q21,3 21,7 L21,17 Q21,21 17,21 L7,21 Q3,21 3,17 L3,7 Q3,3 7,3 Z"),
        new(ShapeKind.Ellipse,"Elipsa","M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3"),
        new(ShapeKind.Triangle,"Trójkąt","M12,3 L22,21 2,21 Z"),
        new(ShapeKind.Arrow,"Strzałka","M3,12 L21,12 M15,6 L21,12 15,18"),
        new(ShapeKind.Polygon,"Wielokąt","M6,3 L19,5 22,16 12,22 2,14 Z"),
        new(ShapeKind.Heart,"Serce","M12,24 C10,21 0,14 0,7 C0,-1 9,-2 12,5 C15,-2 24,-1 24,7 C24,14 14,21 12,24 Z"),
        new(ShapeKind.Star,"Gwiazda","M12,0 L15,8 24,9 17,15 19,24 12,19 5,24 7,15 0,9 9,8 Z"),
        new(ShapeKind.Diamond,"Romb","M12,0 L24,12 12,24 0,12 Z"),
        new(ShapeKind.Pentagon,"Pięciokąt","M12,0 L24,9 19,24 5,24 0,9 Z"),
        new(ShapeKind.Hexagon,"Sześciokąt","M6,0 L18,0 24,12 18,24 6,24 0,12 Z"),
        new(ShapeKind.Trapezoid,"Trapez","M6,0 L18,0 24,24 0,24 Z"),
        new(ShapeKind.Lightning,"Błyskawica","M13,0 L2,14 11,14 8,24 22,8 13,8 Z"),
        new(ShapeKind.SpeechBubble,"Dymek","M4,1 L20,1 Q24,1 24,5 L24,15 Q24,19 20,19 L12,19 5,24 6,19 4,19 Q0,19 0,15 L0,5 Q0,1 4,1 Z"),
        new(ShapeKind.Plus,"Krzyżyk","M8,0 L16,0 16,8 24,8 24,16 16,16 16,24 8,24 8,16 0,16 0,8 8,8 Z")
    };
}
