namespace Paintly.Services;

/// <summary>Per-user preferences. Defaults keep the application's current behaviour.</summary>
public sealed class AppSettings
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    /// <summary>"pl" (default) or "en".</summary>
    public string Language { get; set; } = "pl";
    /// <summary>"Dark" (default), "Light" or "System".</summary>
    public string Theme { get; set; } = "Dark";
    public bool UsePenPressure { get; set; } = true;
    public bool DrawWithTouch { get; set; }
    public bool PalmProtection { get; set; } = true;
    /// <summary>"Full" (default) or "Compact" interface layout.</summary>
    public string LayoutMode { get; set; } = "Full";
    public bool ShowRightSidebar { get; set; } = true;
    public bool AlphaMove { get; set; } = true;
    public bool WandContiguous { get; set; } = true;
    /// <summary>Special paint style: "" (solid), "gold" or "rainbow".</summary>
    public string SpecialColor { get; set; } = "";
    /// <summary>Secondary colour, used with the right mouse button.</summary>
    public string SecondaryColor { get; set; } = "#FFFFFF";
    public List<string> CustomPalette { get; set; } = new();
    public List<string> RecentColors { get; set; } = new();
    /// <summary>Per tool or brush variant: size, opacity and stabilisation, remembered between selections.</summary>
    public Dictionary<string, ToolPreset> ToolPresets { get; set; } = new();

    public const int MaxCustomColors = 8;
    public const int MaxRecentColors = 12;

    public static bool IsHexColor(string? value) =>
        value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    /// <summary>Clamps and replaces invalid values so one bad field cannot break startup.</summary>
    public AppSettings Normalized()
    {
        if (Language is not ("pl" or "en")) Language = "pl";
        if (Theme is not ("Dark" or "Light" or "System")) Theme = "Dark";
        if (LayoutMode is not ("Full" or "Compact")) LayoutMode = "Full";
        if (SpecialColor is not ("gold" or "rainbow")) SpecialColor = "";
        if (!IsHexColor(SecondaryColor)) SecondaryColor = "#FFFFFF";
        CustomPalette = (CustomPalette ?? new()).Where(IsHexColor).Select(c => c.ToUpperInvariant()).Distinct().Take(MaxCustomColors).ToList();
        RecentColors = (RecentColors ?? new()).Where(IsHexColor).Select(c => c.ToUpperInvariant()).Distinct().Take(MaxRecentColors).ToList();
        ToolPresets ??= new();
        if (ToolPresets.Remove("Pędzel", out var brushPreset) && !ToolPresets.ContainsKey("Pisak")) ToolPresets["Pisak"] = brushPreset;
        if (ToolPresets.Remove("Marker", out var markerPreset) && !ToolPresets.ContainsKey("Zakreślacz")) ToolPresets["Zakreślacz"] = markerPreset;
        ToolPresets.Remove("Tusz");
        foreach (var preset in ToolPresets.Values)
        {
            preset.Size = Math.Clamp(preset.Size, 1, 150);
            preset.Opacity = Math.Clamp(preset.Opacity, 1, 100);
            preset.Stabilization = Math.Clamp(preset.Stabilization, 0, 100);
        }
        Version = CurrentVersion;
        return this;
    }
}

public sealed class ToolPreset
{
    public double Size { get; set; } = 24;
    public double Opacity { get; set; } = 80;
    public double Stabilization { get; set; } = 0;
}
