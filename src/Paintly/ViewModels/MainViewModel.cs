using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Paintly.Models;
namespace Paintly.ViewModels;
public sealed partial class MainViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    public DocumentInfo Document => new(Engine.Width, Engine.Height);
    public IReadOnlyList<ToolDescriptor> Tools { get; } = new[] {
        new ToolDescriptor("Pędzel", "M3,20 L7,14 17,4 21,8 11,18 Z M7,14 L11,18", "Rysowanie"),
        new("Ołówek", "M4,20 L5,15 17,3 21,7 9,19 Z", "Rysowanie"),
        new("Tusz", "M12,2 L20,15 12,22 4,15 Z M12,8 L12,17", "Rysowanie"),
        new("Marker", "M4,19 L7,13 17,3 21,7 11,17 Z M3,22 L11,22", "Rysowanie"),
        new("Aerograf", "M4,15 L14,5 19,10 9,20 Z M18,3 L21,2 M21,6 L24,6", "Rysowanie"),
        new("Kredka", "M4,21 L6,14 16,4 20,8 10,18 Z", "Rysowanie"),
        new("Pastel", "M3,17 L14,6 21,13 10,24 Z M14,6 L17,3 24,10 21,13", "Rysowanie"),
        new("Akwarela", "M12,2 C12,8 4,11 4,16 A8,8 0 0 0 20,16 C20,11 12,8 12,2 Z", "Rysowanie"),
        new("Kaligrafia", "M12,2 L17,17 22,21 2,21 7,17 Z M12,8 L12,21", "Rysowanie"),
        new("Gumka", "M3,15 L14,4 22,12 11,23 3,15 Z M8,10 L16,18", "Rysowanie"),
        new("Wiadro", "M3,12 L12,3 21,12 12,21 Z M3,12 L21,12 M20,16 L22,21", "Edycja"),
        new("Pipeta", "M3,21 L6,15 17,4 21,8 10,19 Z M14,3 L22,11", "Edycja"),
        new("Tekst", "M3,4 L21,4 M12,4 L12,22 M8,22 L16,22", "Edycja"),
        new("Figury", "M3,3 L14,3 14,14 3,14 Z M17,12 L23,23 11,23 Z", "Edycja"),
        new("Zaznaczanie", "M3,8 L3,3 8,3 M16,3 L21,3 21,8 M21,16 L21,21 16,21 M8,21 L3,21 3,16", "Edycja"),
        new("Kadrowanie", "M6,2 L6,18 22,18 M2,6 L18,6 18,22", "Edycja"),
        new("Przesuwanie", "M12,2 L12,22 M2,12 L22,12 M8,6 L12,2 16,6 M8,18 L12,22 16,18 M6,8 L2,12 6,16 M18,8 L22,12 18,16", "Edycja") };
    private ToolDescriptor? activeBrush;
    public ToolDescriptor ActiveBrush => activeBrush ?? Tools[0];
    private ToolDescriptor? selectedTool;
    public ToolDescriptor SelectedTool { get => selectedTool ?? Tools[0]; set { if (value is null || !value.IsAvailable) return; if(value.Group=="Rysowanie" && value.Name!="Gumka") { activeBrush=value; Changed(nameof(ActiveBrush)); } selectedTool = value; Changed(); Changed(nameof(ToolTitle)); ToolChanged(); } }
    public string ToolTitle => SelectedTool.Name;
    private double size = 24, opacity = 80, stabilization = 50, zoom = 35;
    public double BrushSize { get => size; set { size = Math.Clamp(value,1,150); Changed(); } }
    public double Opacity { get => opacity; set { opacity = Math.Clamp(value,1,100); Changed(); } }
    public double Stabilization { get => stabilization; set { stabilization = Math.Clamp(value,0,100); Changed(); } }
    public double Zoom { get => zoom; set { zoom = double.IsFinite(value)?Math.Clamp(value,10,150):zoom; Changed(); Changed(nameof(CanvasWidth)); Changed(nameof(CanvasHeight)); } }
    private bool drawWithTouch, usePenPressure=true, palmProtection=true;
    public bool DrawWithTouch { get=>drawWithTouch; set { if(drawWithTouch==value) return; drawWithTouch=value; Changed(); CancelInteraction?.Invoke(); } }
    public bool UsePenPressure { get=>usePenPressure; set { if(usePenPressure==value) return; usePenPressure=value; Changed(); CancelInteraction?.Invoke(); } }
    public bool PalmProtection { get=>palmProtection; set { if(palmProtection==value) return; palmProtection=value; Changed(); CancelInteraction?.Invoke(); } }
    public double CanvasWidth => Document.Width * Zoom / 100;
    public double CanvasHeight => Document.Height * Zoom / 100;
    public string[] Palette { get; } = ["#399CFF", "#FFFFFF", "#17191E", "#83868D", "#FF514A", "#FFAB36", "#FFE34D", "#5DD177", "#20B6BE", "#497EFF", "#8A55E8", "#DF58D7", "#F5A0C5"];
    private IBrush color = Brush.Parse("#399CFF");
    private string colorHex="#399CFF";
    public IBrush SelectedColor { get => color; set { color=value; colorHex=value is ISolidColorBrush b?$"#{b.Color.R:X2}{b.Color.G:X2}{b.Color.B:X2}":"#399CFF"; Changed(); Changed(nameof(ColorHex)); Changed(nameof(IsColorHexValid)); } }
    public string ColorHex
    {
        get=>colorHex;
        set { colorHex=value??""; Changed(); Changed(nameof(IsColorHexValid)); if(IsColorHexValid) { color=Brush.Parse(colorHex); Changed(nameof(SelectedColor)); } }
    }
    public bool IsColorHexValid => colorHex.Length==7 && colorHex[0]=='#' && colorHex.Skip(1).All(Uri.IsHexDigit);
}




