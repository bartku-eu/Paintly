using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Paintly.Models;
using Paintly.Services;
namespace Paintly.ViewModels;
public sealed partial class MainViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    public DocumentInfo Document => new(Engine.Width, Engine.Height);
    public IReadOnlyList<ToolDescriptor> Tools { get; } = new[] {
        new ToolDescriptor("Pędzel", "M3,21 C3,18 4,16 6,15 L15,6 19,10 10,19 C9,21 7,22 4,22 Z M15,6 L19,10 M6,15 L10,19", "Rysowanie"),
        new("Ołówek", "M4,20 L4.8,15.8 16,4.6 19.4,8 8.2,19.2 Z M4.8,15.8 L8.2,19.2 M14.8,6 L18.2,9.4", "Rysowanie"),
        new("Tusz", "M12,2 L18,14 12,22 6,14 Z M12,8 L12,17", "Rysowanie"),
        new("Marker", "M5,20 L7,14 16,5 20,9 11,18 Z M4,22 L12,22 M17,4 L20,7", "Rysowanie"),
        new("Aerograf", "M9,8 L9,21 16,21 16,8 Z M9,8 L9,5 16,5 16,8 M12.5,3 L12.5,5 M19,4 L21,2 M20,9 L22,9 M19,13 L21,15", "Rysowanie"),
        new("Kredka", "M5,21 L7,14 16,5 20,9 11,18 Z M7,14 L11,18 M9,10 L13,14", "Rysowanie"),
        new("Pastel", "M6,19 L14,11 17,14 9,22 Z M14,11 L16,8 20,12 17,15", "Rysowanie"),
        new("Akwarela", "M12,3 C12,9 5,12 5,16 A7,7 0 0 0 19,16 C19,12 12,9 12,3 Z M9,16 A3,3 0 0 0 12,19", "Rysowanie"),
        new("Kaligrafia", "M12,2 L16,9 12,22 8,9 Z M12,2 L12,22 M8,9 L16,9", "Rysowanie"),
        new("Gumka", "M3,16 L13,6 21,14 14,21 10,21 3,17 Z M9,10 L17,18", "Rysowanie"),
        new("Wiadro", "M4,12 L12,4 20,12 12,20 Z M4,12 L20,12 M6,11 C7,5 17,5 18,11 M18,16 L20,21", "Edycja"),
        new("Pipeta", "M3,21 L3,17 13,7 17,11 7,21 Z M12,4 L20,12 M16,2 L22,8 20,10 14,4 Z", "Edycja"),
        new("Tekst", "M3,4 L21,4 M12,4 L12,22 M8,22 L16,22", "Edycja"),
        new("Figury", "M3,3 L14,3 14,14 3,14 Z M17,12 L23,23 11,23 Z", "Edycja"),
        new("Zaznaczanie", "M3,8 L3,3 8,3 M16,3 L21,3 21,8 M21,16 L21,21 16,21 M8,21 L3,21 3,16", "Edycja"),
        new("Kadrowanie", "M6,2 L6,18 22,18 M2,6 L18,6 18,22", "Edycja"),
        new("Przesuwanie", "M12,2 L12,22 M2,12 L22,12 M8,6 L12,2 16,6 M8,18 L12,22 16,18 M6,8 L2,12 6,16 M18,8 L22,12 18,16", "Edycja") };
    private ToolDescriptor? activeBrush;
    public ToolDescriptor ActiveBrush => activeBrush ?? Tools[0];
    private ToolDescriptor? selectedTool;
    public ToolDescriptor SelectedTool { get => selectedTool ?? Tools[0]; set { if (value is null || !value.IsAvailable) return; if(selectedTool is not null) StoreToolPreset(selectedTool.Name); if(value.Group=="Rysowanie" && value.Name!="Gumka") { activeBrush=value; Changed(nameof(ActiveBrush)); } selectedTool = value; LoadToolPreset(value.Name); SaveSettings(); Changed(); Changed(nameof(ToolTitle)); ToolChanged(); } }
    public string ToolTitle => Localizer.T(SelectedTool.Name);
    private double size = 24, opacity = 80, stabilization = 50, zoom = 35;
    public double BrushSize { get => size; set { size = Math.Clamp(value,1,150); Changed(); } }
    public double Opacity { get => opacity; set { opacity = Math.Clamp(value,1,100); Changed(); } }
    public double Stabilization { get => stabilization; set { stabilization = Math.Clamp(value,0,100); Changed(); } }
    public double Zoom { get => zoom; set { zoom = double.IsFinite(value)?Math.Clamp(value,10,150):zoom; Changed(); Changed(nameof(CanvasWidth)); Changed(nameof(CanvasHeight)); } }
    public AppSettings Settings { get; private set; } = new();
    private readonly Action<AppSettings>? persistSettings;
    public bool DrawWithTouch { get=>Settings.DrawWithTouch; set { if(Settings.DrawWithTouch==value) return; Settings.DrawWithTouch=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public bool UsePenPressure { get=>Settings.UsePenPressure; set { if(Settings.UsePenPressure==value) return; Settings.UsePenPressure=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public bool PalmProtection { get=>Settings.PalmProtection; set { if(Settings.PalmProtection==value) return; Settings.PalmProtection=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public string Language { get=>Settings.Language; set { if(Settings.Language==value) return; Settings.Language=value; Localizer.SetLanguage(value); SaveSettings(); Changed(); Changed(nameof(ToolHelp)); Changed(nameof(ToolTitle)); Changed(nameof(DocumentTitle)); } }
    public string Theme { get=>Settings.Theme; set { if(Settings.Theme==value) return; Settings.Theme=value; SaveSettings(); Changed(); ThemeChanged?.Invoke(); } }
    public event Action? ThemeChanged;
    public void ApplySettings(AppSettings settings, Action<AppSettings>? persist = null)
    {
        Settings=settings;
        Localizer.SetLanguage(settings.Language);
        Changed(nameof(UsePenPressure)); Changed(nameof(DrawWithTouch)); Changed(nameof(PalmProtection)); Changed(nameof(Language)); Changed(nameof(Theme));
        ThemeChanged?.Invoke();
    }
    private void SaveSettings() => persistSettings?.Invoke(Settings);
    public double CanvasWidth => Document.Width * Zoom / 100;
    public double CanvasHeight => Document.Height * Zoom / 100;
    // First 12 are the basic colours shown in the footer (first 8 in compact mode); the rest are extra shades.
    public string[] Palette { get; } =
    [
        "#17191E", "#FFFFFF", "#8A8A8A", "#DC2626", "#FFE34D", "#5DD177",
        "#399CFF", "#8A55E8", "#F97316", "#22D3EE", "#F5A0C5", "#C08457",
        "#4A4A4A", "#D9D9D9", "#7F1D1D", "#FF514A", "#FFAB36", "#14532D",
        "#20B6BE", "#1E3A8A", "#2563EB", "#6366F1", "#DF58D7", "#92400E"
    ];
    private IBrush color = Brush.Parse("#399CFF");
    private string colorHex="#399CFF";
    public IBrush SelectedColor { get => color; set { color=value; colorHex=value is ISolidColorBrush b?$"#{b.Color.R:X2}{b.Color.G:X2}{b.Color.B:X2}":"#399CFF"; RememberRecent(colorHex); Changed(); Changed(nameof(ColorHex)); Changed(nameof(IsColorHexValid)); } }
    public string ColorHex
    {
        get=>colorHex;
        set { colorHex=value??""; Changed(); Changed(nameof(IsColorHexValid)); if(IsColorHexValid) { color=Brush.Parse(colorHex); Changed(nameof(SelectedColor)); } }
    }
    public bool IsColorHexValid => colorHex.Length==7 && colorHex[0]=='#' && colorHex.Skip(1).All(Uri.IsHexDigit);
}




