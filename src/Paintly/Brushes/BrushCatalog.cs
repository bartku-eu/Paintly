namespace Paintly.Brushes;

public enum BrushKind { Round, Pencil, FountainPen, Marker, Airbrush, Crayon, Pastel, Charcoal, OilBrush, Watercolor, Calligraphy }

public sealed record BrushPreset(BrushKind Kind, string Name, string Description)
{
    public string LocalName => Services.Localizer.T(Name);
    public string LocalDescription => Services.Localizer.T(Description);
    public float EffectiveSize(float size) => Math.Clamp(size, 1, Kind == BrushKind.Pencil ? 8 : 150);
    public byte StrokeOpacity(byte opacity) => Kind == BrushKind.Marker ? (byte)Math.Round(opacity * .55) : opacity;
    public float Spacing(float size) => Math.Max(.5f, size * (Kind switch
    {
        BrushKind.Airbrush => .16f,
        BrushKind.Pencil => .14f,
        BrushKind.Watercolor => .09f,
        BrushKind.Calligraphy => .07f,
        BrushKind.Charcoal => .07f,
        BrushKind.OilBrush => .06f,
        _ => .1f
    }));
}

public static class BrushCatalog
{
    public static IReadOnlyList<BrushPreset> Presets { get; } = new[]
    {
        new BrushPreset(BrushKind.Round, "Pisak", "Równy, kryjący ślad pisaka. Krycie jest nakładane raz na całe pociągnięcie."),
        new(BrushKind.Pencil, "Ołówek", "Cienka, miękka kreska grafitowa z delikatnym ziarnem papieru. Rozmiar do 8 px."),
        new(BrushKind.FountainPen, "Pióro wieczne", "Ostra linia pióra: cieńsza w górę, grubsza w dół, z płynną zmianą grubości i zwężanymi końcami."),
        new(BrushKind.Marker, "Zakreślacz", "Półprzezroczysta, ścięta końcówka zakreślacza. Kolejne pociągnięcia przyciemniają kolor."),
        new(BrushKind.Airbrush, "Aerograf", "Miękka mgiełka z drobnym rozpryskiem. Krycie reguluje siłę koloru; przytrzymanie go zagęszcza."),
        new(BrushKind.Crayon, "Kredka", "Sucha, ostra kredka: mocne ziarno papieru i wyraźne prześwity."),
        new(BrushKind.Pastel, "Pastel", "Miękki, szeroki, pudrowy ślad o gęstym kryciu i rozmytych brzegach."),
        new(BrushKind.Charcoal, "Węgiel", "Matowy, szeroki ślad węgla: mocne ziarno, dymne brzegi i smugowy charakter."),
        new(BrushKind.OilBrush, "Pędzel olejny", "Kryjący pędzel z widocznymi smugami włosia zależnymi od kierunku ruchu."),
        new(BrushKind.Watercolor, "Akwarela", "Lekkie, przezroczyste plamy z ciemniejszym brzegiem. Uproszczony efekt bez symulacji wody."),
        new(BrushKind.Calligraphy, "Kaligrafia", "Płaska stalówka pod kątem 45°. Szerokość śladu zależy od kierunku ruchu.")
    };

    public static IReadOnlyList<BrushPreset> Items => Presets;
    public static BrushPreset Get(BrushKind kind) => Presets.First(p => p.Kind == kind);
    public static BrushPreset? Find(string name) => Presets.FirstOrDefault(p => p.Name == name);
}
