using Paintly.Services;
namespace Paintly.Models;
public sealed record ToolDescriptor(string Name, string Path, string Group) { public bool IsAvailable => Brushes.BrushCatalog.Find(Name) is not null || Name is "Gumka" or "Wiadro" or "Pipeta" or "Kursor" or "Tekst" or "Figury" or "Zaznaczanie" or "Kadrowanie" or "Przesuwanie" or "Różdżka"; public string Hint => Brushes.BrushCatalog.Find(Name)?.LocalDescription ?? (IsAvailable ? Name : Localizer.T("Dostępne w kolejnych etapach")); }
public sealed record DocumentInfo(int Width = 1920, int Height = 1280)
{
    public string Dimensions => $"{Width} × {Height} px";
}


