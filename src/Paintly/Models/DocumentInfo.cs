namespace Paintly.Models;
public sealed record ToolDescriptor(string Name, string Path, string Group) { public bool IsAvailable => Brushes.BrushCatalog.Find(Name) is not null || Name is "Gumka" or "Wiadro" or "Pipeta" or "Tekst" or "Figury" or "Zaznaczanie" or "Kadrowanie" or "Przesuwanie"; public string Hint => Brushes.BrushCatalog.Find(Name)?.Description ?? (IsAvailable ? Name : "Dostępne w kolejnych etapach"); }
public sealed record DocumentInfo(int Width = 1920, int Height = 1280)
{
    public string Dimensions => $"{Width} × {Height} px";
}


