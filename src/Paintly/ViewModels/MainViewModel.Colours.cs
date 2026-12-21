using Avalonia.Media;
using Paintly.Services;
using SkiaSharp;

namespace Paintly.ViewModels;

/// <summary>Primary and secondary colours, recent and custom palettes, and per-tool memory.</summary>
public sealed partial class MainViewModel
{
    private string secondaryHex = "#FFFFFF";

    public string SecondaryColorHex => secondaryHex;
    public IBrush SecondaryColor => Brush.Parse(secondaryHex);
    public IReadOnlyList<string> CustomColors => Settings.CustomPalette.ToArray();
    public IReadOnlyList<string> RecentColors => Settings.RecentColors.ToArray();
    private bool compactLayout;
    /// <summary>Narrow windows hide the custom/recent groups and show fewer palette swatches in the footer.</summary>
    public bool CompactLayout { get => compactLayout; set { if (compactLayout == value) return; compactLayout = value; Changed(nameof(CompactLayout)); Changed(nameof(FooterPalette)); Changed(nameof(ShowFooterExtras)); Changed(nameof(HasFooterRecent)); } }
    public bool ShowFooterExtras => !compactLayout;
    public IReadOnlyList<string> FooterPalette => Palette.Take(compactLayout ? 8 : Palette.Length / 2).ToArray();
    public IReadOnlyList<string> FooterRecentColors => RecentColors.Take(AppSettings.MaxRecentColors / 2).ToArray();
    public bool HasFooterRecent => FooterRecentColors.Count > 0;
    public SKColor SecondarySkColor => SKColor.Parse(secondaryHex);

    public void SetPrimaryHex(string hex)
    {
        if (!AppSettings.IsHexColor(hex)) return;
        SelectedColor = Brush.Parse(hex.ToUpperInvariant());
    }

    public void SetSecondaryHex(string hex)
    {
        if (!AppSettings.IsHexColor(hex)) return;
        secondaryHex = hex.ToUpperInvariant();
        Settings.SecondaryColor = secondaryHex;
        SaveSettings();
        Changed(nameof(SecondaryColorHex)); Changed(nameof(SecondaryColor)); Changed(nameof(SecondarySkColor));
    }

    public void SwapColors()
    {
        var primary = ColorHex;
        var secondary = secondaryHex;
        SetSecondaryHex(primary);
        SetPrimaryHex(secondary);
    }

    public void AddCustomColor()
    {
        var hex = ColorHex.ToUpperInvariant();
        if (!AppSettings.IsHexColor(hex) || Settings.CustomPalette.Contains(hex)) return;
        if (Settings.CustomPalette.Count >= AppSettings.MaxCustomColors) { SetStatus(Localizer.F("Paleta własna jest pełna (maks. {0} kolorów).", AppSettings.MaxCustomColors)); return; }
        Settings.CustomPalette.Add(hex);
        SaveSettings(); Changed(nameof(CustomColors));
    }

    public void RemoveCustomColor(string hex)
    {
        if (Settings.CustomPalette.Remove(hex.ToUpperInvariant())) { SaveSettings(); Changed(nameof(CustomColors)); }
    }

    private void RememberRecent(string hex)
    {
        hex = hex.ToUpperInvariant();
        Settings.RecentColors.Remove(hex);
        Settings.RecentColors.Insert(0, hex);
        if (Settings.RecentColors.Count > AppSettings.MaxRecentColors) Settings.RecentColors.RemoveRange(AppSettings.MaxRecentColors, Settings.RecentColors.Count - AppSettings.MaxRecentColors);
        SaveSettings(); Changed(nameof(RecentColors)); Changed(nameof(FooterRecentColors)); Changed(nameof(HasFooterRecent));
    }

    private static readonly (double Size, double Opacity, double Stabilization) DefaultPreset = (24, 80, 50);

    private string PresetKey => SelectedTool.Name;

    /// <summary>Writes the current tool values into the preset store; persisted on tool switch and on close.</summary>
    private void StoreToolPreset(string name)
    {
        Settings.ToolPresets[name] = new ToolPreset { Size = size, Opacity = opacity, Stabilization = stabilization };
    }

    private void LoadToolPreset(string name)
    {
        var preset = Settings.ToolPresets.TryGetValue(name, out var stored) ? stored : null;
        size = preset?.Size ?? DefaultPreset.Size;
        opacity = preset?.Opacity ?? DefaultPreset.Opacity;
        stabilization = preset?.Stabilization ?? DefaultPreset.Stabilization;
        Changed(nameof(BrushSize)); Changed(nameof(Opacity)); Changed(nameof(Stabilization));
    }

    public AsyncCommand ResetToolCommand => resetToolCommand ??= new AsyncCommand(() => { ResetTool(); return Task.CompletedTask; }, () => true);
    private AsyncCommand? resetToolCommand;

    public void ResetTool()
    {
        Settings.ToolPresets.Remove(PresetKey);
        LoadToolPreset(PresetKey);
        SaveSettings();
        SetStatus(Localizer.F("Przywrócono domyślne ustawienia: {0}", ToolTitle));
    }

    public void FlushToolPreset()
    {
        StoreToolPreset(PresetKey);
        SaveSettings();
    }
}
