using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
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
        new ToolDescriptor("Pisak", "M5,20 C5,17 6,15 8,13.5 L15,6.5 C16.2,5.3 18,5.3 19.2,6.5 C20.4,7.7 20.4,9.5 19.2,10.7 L12,17.5 C10.5,19.5 8.5,20.5 5,20 Z M13.5,8 L16.5,11", "Rysowanie"),
        new("Ołówek", "M4,20 L5.5,15.5 L15.5,5.5 C16.5,4.5 18.5,4.5 19.5,5.5 C20.5,6.5 20.5,8.5 19.5,9.5 L9.5,19.5 L4,20 Z M14,7 L17,10", "Rysowanie"),
        new("Pióro wieczne", "M12,3 C12,3 18,9 18,14 L12,21 L6,14 C6,9 12,3 12,3 Z M12,8 L12,13 M12,15.5 L12,15.6", "Rysowanie"),
        new("Zakreślacz", "M5,19 L8,13 L15.5,5.5 C16.5,4.5 18.5,4.5 19.5,5.5 C20.5,6.5 20.5,8.5 19.5,9.5 L12,17 L5,20 Z M12.5,8 L16,11.5 M4,21 L10,21", "Rysowanie"),
        new("Aerograf", "M8,8 L8,20 C8,20.6 8.4,21 9,21 L15,21 C15.6,21 16,20.6 16,20 L16,8 C16,7.4 15.6,7 15,7 L9,7 C8.4,7 8,7.4 8,8 Z M9,7 L9,5 C9,4.4 9.4,4 10,4 L14,4 C14.6,4 15,4.4 15,5 L15,7 M12,10 L12,15 M18,5 L20,3 M19,9 L21,9 M18,13 L20,15", "Rysowanie"),
        new("Kredka", "M6,21 L6,16 L14,5 C15,3.8 16.8,3.5 18,4.5 C19.2,5.5 19.5,7.3 18.5,8.5 L10,19 L6,21 Z M13,7 L17,10.5", "Rysowanie"),
        new("Pastel", "M7,18 C6,19 6,21 7,22 C8,23 10,23 11,22 L19,13 C20,12 20,10 19,9 L15,5 C14,4 12,4 11,5 Z M13,7 L17,11", "Rysowanie"),
        new("Węgiel", "M5,18 L9,6 C9.5,4.8 10.8,4.2 12,4.6 L19,7 C20.2,7.5 20.8,8.8 20.4,10 L17,19 C16.5,20.2 15.2,20.8 14,20.4 L7,18.5 C5.8,18.2 4.7,19 5,18 Z M9,9 L16,14", "Rysowanie"),
        new("Pędzel olejny", "M14,4 L20,10 M5,20 C5,16 6,13 9,11 L13,7 L17,11 L13,15 C11,18 8,20 5,20 Z M9,12 L12,15", "Rysowanie"),
        new("Akwarela", "M12,3 C12,9 5,12 5,16 A7,7 0 0 0 19,16 C19,12 12,9 12,3 Z M9,16 A3,3 0 0 0 12,19", "Rysowanie"),
        new("Kaligrafia", "M4,20 L7,9 L14,4 L20,10 L13,19 Z M9,10 L15,16 M12,17 L18,14", "Rysowanie"),
        new("Gumka", "M4,15 L12,7 C13,6 14.6,6 15.6,7 L19,10.4 C20,11.4 20,13 19,14 L12,21 L8,21 C7.5,21 7,20.8 6.6,20.4 L4,17.8 C3,16.8 3,16 4,15 Z M9,10 L16,17 M9,21 L19,21", "Rysowanie"),
        new("Kursor", "M6,3 L6,19 L10.5,15 L13.5,21 L16,19.5 L13,13.5 L19,13 Z", "Edycja"),
        new("Wiadro", "M19,11 L11,3 L2.4,11.6 A2,2 0 0 0 2.4,14.4 L7.6,19.6 C8.4,20.4 9.6,20.4 10.4,19.6 L19,11 Z M5,2 L10,7 M2,13 L17,13 M22,20 A2,2 0 1 1 18,20 C18,18.4 19.7,17.6 20,16 C20.3,17.6 22,18.4 22,20 Z", "Edycja"),
        new("Pipeta", "M2,22 L3,21 L6,21 L15,12 M3,21 L3,18 L12,9 M15,6 L18.4,2.6 A2.1,2.1 0 1 1 21.4,5.6 L18,9 L18.4,9.4 A2.1,2.1 0 1 1 15.4,12.4 L11.6,8.6 A2.1,2.1 0 1 1 14.6,5.6 L15,6 Z", "Edycja"),
        new("Tekst", "M5,6 L5,4 L19,4 L19,6 M12,4 L12,20 M8.5,20 L15.5,20", "Edycja"),
        new("Figury", "M3,3 L14,3 14,14 3,14 Z M17,12 L23,23 11,23 Z", "Edycja"),
        new("Zaznaczanie", "M4,9 L4,6 C4,4.9 4.9,4 6,4 L9,4 M15,4 L18,4 C19.1,4 20,4.9 20,6 L20,9 M20,15 L20,18 C20,19.1 19.1,20 18,20 L15,20 M9,20 L6,20 C4.9,20 4,19.1 4,18 L4,15", "Edycja"),
        new("Kadrowanie", "M7,3 L7,17 C7,18.1 7.9,19 9,19 L21,19 M3,7 L15,7 C16.1,7 17,7.9 17,9 L17,21", "Edycja"),
        new("Różdżka", "M3.5,20.5 L13.5,10.5 M17.5,2.5 L19,5.5 L22,7 L19,8.5 L17.5,11.5 L16,8.5 L13,7 L16,5.5 Z M5,5 L5,5.01 M8.5,2.5 L8.5,2.51 M3,11 L3,11.01 M20,15 L20,15.01 M20.5,19.5 L20.5,19.51", "Edycja"),
        new("Przesuwanie", "M12,3 L12,21 M3,12 L21,12 M8.5,6.5 L12,3 L15.5,6.5 M8.5,17.5 L12,21 L15.5,17.5 M6.5,8.5 L3,12 L6.5,15.5 M17.5,8.5 L21,12 L17.5,15.5", "Edycja") };
    private ToolDescriptor? activeBrush;
    public ToolDescriptor ActiveBrush => activeBrush ?? Tools[0];
    private ToolDescriptor? selectedTool;
    public ToolDescriptor SelectedTool { get => selectedTool ?? Tools[0]; set { if (value is null || !value.IsAvailable) return; if(selectedTool is not null) StoreToolPreset(selectedTool.Name); if(value.Group=="Rysowanie" && value.Name!="Gumka") { activeBrush=value; Changed(nameof(ActiveBrush)); } selectedTool = value; LoadToolPreset(value.Name); SaveSettings(); Changed(); Changed(nameof(ToolTitle)); ToolChanged(); } }
    public string ToolTitle => Localizer.T(SelectedTool.Name);
    private double size = 24, opacity = 80, stabilization = 0, zoom = 35;
    public double BrushSize { get => size; set { size = Math.Clamp(value,1,150); Changed(); } }
    public double Opacity { get => opacity; set { opacity = Math.Clamp(value,1,100); Changed(); } }
    public double Stabilization { get => stabilization; set { stabilization = Math.Clamp(value,0,100); Changed(); } }
    public double Zoom { get => zoom; set { zoom = double.IsFinite(value)?Math.Clamp(value,10,150):zoom; Changed(); Changed(nameof(CanvasWidth)); Changed(nameof(CanvasHeight)); } }
    public AppSettings Settings { get; private set; } = new();
    private readonly Action<AppSettings>? persistSettings;
    public bool DrawWithTouch { get=>Settings.DrawWithTouch; set { if(Settings.DrawWithTouch==value) return; Settings.DrawWithTouch=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public bool UsePenPressure { get=>Settings.UsePenPressure; set { if(Settings.UsePenPressure==value) return; Settings.UsePenPressure=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public bool PalmProtection { get=>Settings.PalmProtection; set { if(Settings.PalmProtection==value) return; Settings.PalmProtection=value; SaveSettings(); Changed(); CancelInteraction?.Invoke(); } }
    public string LayoutMode { get=>Settings.LayoutMode; set { if(Settings.LayoutMode==value || value is not ("Full" or "Compact")) return; Settings.LayoutMode=value; Settings.ShowRightSidebar=true; SaveSettings(); Changed(); Changed(nameof(ShowRightSidebar)); } }
    public bool ShowRightSidebar { get=>Settings.ShowRightSidebar; set { if(Settings.ShowRightSidebar==value) return; Settings.ShowRightSidebar=value; SaveSettings(); Changed(); } }
    public string Language { get=>Settings.Language; set { if(Settings.Language==value) return; Settings.Language=value; Localizer.SetLanguage(value); SaveSettings(); Changed(); Changed(nameof(ToolHelp)); Changed(nameof(ToolTitle)); Changed(nameof(ShapeLabel)); Changed(nameof(CropShortText)); Changed(nameof(DocumentName)); Changed(nameof(DocumentTitle)); } }
    public string Theme { get=>Settings.Theme; set { if(Settings.Theme==value) return; Settings.Theme=value; SaveSettings(); Changed(); ThemeChanged?.Invoke(); } }
    public event Action? ThemeChanged;
    public void ApplySettings(AppSettings settings, Action<AppSettings>? persist = null)
    {
        Settings=settings;
        Localizer.SetLanguage(settings.Language);
        Changed(nameof(UsePenPressure)); Changed(nameof(DrawWithTouch)); Changed(nameof(PalmProtection)); Changed(nameof(Language)); Changed(nameof(Theme)); Changed(nameof(LayoutMode)); Changed(nameof(ShowRightSidebar));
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
        "#20B6BE", "#1E3A8A", "#2563EB", "#6366F1", "#DF58D7", "#92400E",
        "#2D3436", "#636E72", "#B2BEC3", "#DFE6E9", "#F5F0E6",
        "#5B2A86", "#9B59B6", "#C39BD3", "#E8DAEF", "#FF6B9D",
        "#00B894", "#55EFC4", "#00CEC9", "#81ECEC", "#0984E3",
        "#0652DD", "#1B1464", "#FDCB6E", "#E17055", "#D63031",
        "#2D6A4F", "#74C69D", "#B08968", "#E6B89C"
    ];
    private IBrush color = Brush.Parse("#399CFF");
    private string colorHex="#399CFF";
    public IBrush SelectedColor { get => color; set { color=value; colorHex=value is ISolidColorBrush b?$"#{b.Color.R:X2}{b.Color.G:X2}{b.Color.B:X2}":"#399CFF"; Settings.SpecialColor=""; SaveSettings(); RememberRecent(colorHex); Changed(); Changed(nameof(ColorHex)); Changed(nameof(IsColorHexValid)); Changed(nameof(SelectedColorBrush)); } }
    private static readonly IBrush GoldSpecial = new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight, GradientStops = { new GradientStop(Color.Parse("#FFF3B0"), 0), new GradientStop(Color.Parse("#D9A62E"), .55), new GradientStop(Color.Parse("#9C6B12"), 1) } };
    private static readonly IBrush RainbowSpecial = new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = RelativePoint.BottomRight, GradientStops = { new GradientStop(Color.Parse("#FF4D4D"), 0), new GradientStop(Color.Parse("#FFD24D"), .22), new GradientStop(Color.Parse("#5DD177"), .45), new GradientStop(Color.Parse("#22D3EE"), .65), new GradientStop(Color.Parse("#399CFF"), .82), new GradientStop(Color.Parse("#8A55E8"), 1) } };
    public IBrush SelectedColorBrush => Settings.SpecialColor switch { "gold" => GoldSpecial, "rainbow" => RainbowSpecial, _ => SelectedColor };
    public string SpecialColor => Settings.SpecialColor;
    public void SelectSpecial(string id)
    {
        if (id is not ("gold" or "rainbow" or "")) return;
        Settings.SpecialColor = id; SaveSettings();
        Changed(nameof(SpecialColor)); Changed(nameof(SelectedColorBrush));
    }
    public bool AlphaMove { get=>Settings.AlphaMove; set { if(Settings.AlphaMove==value) return; Settings.AlphaMove=value; SaveSettings(); Changed(); } }
    public string ColorHex
    {
        get=>colorHex;
        set { colorHex=value??""; Changed(); Changed(nameof(IsColorHexValid)); if(IsColorHexValid) { color=Brush.Parse(colorHex); Changed(nameof(SelectedColor)); } }
    }
    public bool IsColorHexValid => colorHex.Length==7 && colorHex[0]=='#' && colorHex.Skip(1).All(Uri.IsHexDigit);
}




