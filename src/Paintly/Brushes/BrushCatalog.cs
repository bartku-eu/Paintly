namespace Paintly.Brushes;

public enum BrushKind { Round, Pencil, Ink, Marker, Airbrush, Crayon, Pastel, Watercolor, Calligraphy }

public sealed record BrushPreset(BrushKind Kind, string Name, string Description)
{
    public string LocalName => Services.Localizer.T(Name);
    public string LocalDescription => Services.Localizer.T(Description);
    public float EffectiveSize(float size) => Math.Clamp(size, 1, Kind == BrushKind.Pencil ? 8 : 150);
    public byte StrokeOpacity(byte opacity) => Kind == BrushKind.Marker ? (byte)Math.Round(opacity * .55) : opacity;
    public float Spacing(float size) => Math.Max(.35f, size * (Kind switch
    {
        BrushKind.Airbrush => .12f,
        BrushKind.Watercolor => .05f,
        BrushKind.Calligraphy => .025f,
        _ => .08f
    }));
}

public static class BrushCatalog
{
    public static IReadOnlyList<BrushPreset> Items { get; } = Array.AsReadOnly<BrushPreset>([
        new(BrushKind.Round, "Pędzel", "Okrągły, równy ślad. Krycie jest nakładane raz na całe pociągnięcie."),
        new(BrushKind.Pencil, "Ołówek", "Cienka kreska, rozmiar do 8 px."),
        new(BrushKind.Ink, "Tusz", "Ślad pióra: cienko w górę, pełniej w dół, z delikatnym początkiem i płynną zmianą grubości."),
        new(BrushKind.Marker, "Marker", "Półprzezroczysta, ścięta końcówka. Kolejne pociągnięcia przyciemniają kolor."),
        new(BrushKind.Airbrush, "Aerograf", "Miękka mgiełka z drobnym rozpryskiem. Krycie reguluje siłę koloru; przytrzymanie go zagęszcza."),
        new(BrushKind.Crayon, "Kredka", "Ziarnisty, twardszy ślad z prześwitami faktury papieru."),
        new(BrushKind.Pastel, "Pastel", "Miękki, szeroki ślad o nieregularnym ziarnie i delikatnych brzegach."),
        new(BrushKind.Watercolor, "Akwarela", "Lekkie, przezroczyste plamy z ciemniejszym brzegiem. Uproszczony efekt bez symulacji wody."),
        new(BrushKind.Calligraphy, "Kaligrafia", "Płaska stalówka pod kątem 45°. Szerokość śladu zależy od kierunku ruchu.")
    ]);

    public static BrushPreset? Find(string name) => Items.FirstOrDefault(p => p.Name == name);
    public static BrushPreset Get(BrushKind kind) => Items[(int)kind];
}
