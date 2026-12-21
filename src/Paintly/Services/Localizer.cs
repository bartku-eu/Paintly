using System.ComponentModel;

namespace Paintly.Services;

/// <summary>
/// Polish is the source language: every UI string is written as its Polish text, which is also the lookup key.
/// English translations live in <see cref="English"/>; a missing translation falls back to Polish.
/// </summary>
public static class Localizer
{
    private static readonly Dictionary<string, LocText> Cache = new();
    private static string language = "pl";

    public static string Language => language;
    public static event Action? LanguageChanged;

    public static void SetLanguage(string code)
    {
        code = code == "en" ? "en" : "pl";
        if (code == language) return;
        language = code;
        foreach (var text in Cache.Values) text.Refresh();
        LanguageChanged?.Invoke();
    }

    public static string T(string key) => Translate(key);

    public static string F(string key, params object[] args) => string.Format(Translate(key), args);

    public static string Translate(string key) =>
        language == "en" && English.TryGetValue(key, out var value) ? value : key;

    /// <summary>Observable text for XAML bindings; updates live when the language changes.</summary>
    public static LocText Get(string key)
    {
        if (!Cache.TryGetValue(key, out var text)) Cache[key] = text = new LocText(key);
        return text;
    }

    public static IReadOnlyDictionary<string, string> English => EnglishTable;

    private static readonly Dictionary<string, string> EnglishTable = new()
    {
        ["Nowy"] = "New",
        ["Otwórz"] = "Open",
        ["Zapisz"] = "Save",
        ["Zapisz jako…"] = "Save as…",
        ["Cofnij"] = "Undo",
        ["Ponów"] = "Redo",
        ["Menu aplikacji"] = "Application menu",
        ["Edycja"] = "Edit",
        ["Obraz"] = "Image",
        ["Motyw"] = "Theme",
        ["Ciemny"] = "Dark",
        ["Jasny"] = "Light",
        ["Systemowy"] = "System",
        ["Pełny ekran"] = "Full screen",
        ["O programie…"] = "About…",
        ["Ustawienia…"] = "Settings…",
        ["Zmień rozmiar…"] = "Resize…",
        ["Kadruj zaznaczenie"] = "Crop selection",
        ["Obrót 90° w prawo"] = "Rotate 90° right",
        ["Obrót 90° w lewo"] = "Rotate 90° left",
        ["Obrót 180°"] = "Rotate 180°",
        ["Odbij poziomo"] = "Flip horizontally",
        ["Odbij pionowo"] = "Flip vertically",
        ["Kopiuj"] = "Copy",
        ["Wytnij"] = "Cut",
        ["Wklej"] = "Paste",
        ["Usuń piksele"] = "Delete pixels",
        ["Zaznacz wszystko"] = "Select all",
        ["Usuń zaznaczenie"] = "Clear selection",
        ["Minimalizuj"] = "Minimize",
        ["Maksymalizuj lub przywróć"] = "Maximize or restore",
        ["Zamknij"] = "Close",
        ["Zwiń / rozwiń pasek narzędzi"] = "Collapse or expand the tool bar",
        ["Zwiń lub rozwiń narzędzia"] = "Collapse or expand tools",
        ["Cały obraz"] = "Fit image",
        ["Dopasuj płótno do okna (Ctrl+0)"] = "Fit canvas to window (Ctrl+0)",
        ["Aktualny kolor"] = "Current colour",
        ["Wybierz dowolny kolor z koła barw"] = "Choose any colour from the colour wheel",
        ["Wybierz dowolny kolor"] = "Choose any colour",
        ["Powiększenie"] = "Zoom",
        ["Powiększenie 10–150%"] = "Zoom 10–150%",
        ["Ustawienia"] = "Settings",
        ["Parametry narzędzia"] = "Tool options",
        ["Nowy obraz (Ctrl+N)"] = "New image (Ctrl+N)",
        ["Otwórz obraz (Ctrl+O)"] = "Open image (Ctrl+O)",
        ["Zapisz obraz (Ctrl+S)"] = "Save image (Ctrl+S)",
        ["Cofnij (Ctrl+Z)"] = "Undo (Ctrl+Z)",
        ["Ponów (Ctrl+Y)"] = "Redo (Ctrl+Y)",
        ["Rozmiar"] = "Size",
        ["Rozmiar / kontur"] = "Size / outline",
        ["Krycie"] = "Opacity",
        ["Stabilizacja"] = "Stabilization",
        ["Stabilizacja pociągnięcia"] = "Stroke stabilization",
        ["Tolerancja"] = "Tolerance",
        ["Tolerancja wiadra"] = "Bucket tolerance",
        ["Figura"] = "Shape",
        ["Wypełnienie kolorem konturu"] = "Fill with outline colour",
        ["Tekst"] = "Text",
        ["Czcionka"] = "Font",
        ["Wielkość czcionki (px)"] = "Font size (px)",
        ["Pogrubienie"] = "Bold",
        ["Kursywa"] = "Italic",
        ["Zaznaczenie swobodne (lasso)"] = "Freehand selection (lasso)",
        ["Kadruj"] = "Crop",
        ["Zastosuj kadrowanie (Enter)"] = "Apply crop (Enter)",
        ["Anuluj kadrowanie"] = "Cancel crop",
        ["Wpisz tekst, potem kliknij płótno"] = "Type text, then click the canvas",
        ["Segoe UI"] = "Segoe UI",
        ["Dotyk i rysik"] = "Touch and pen",
        ["Nacisk rysika zmienia grubość"] = "Pen pressure changes thickness",
        ["Rysuj palcem"] = "Draw with finger",
        ["Ogranicz przypadkowy dotyk dłoni"] = "Ignore accidental palm touches",
        ["Obraz"] = "Image",
        ["Język"] = "Language",
        ["Polski"] = "Polish",
        ["English"] = "English",
        ["Wygląd"] = "Appearance",
        ["Gotowe"] = "Done",
        ["O programie"] = "About",
        ["Narzędzie"] = "Tool",
        ["Kolor"] = "Colour",
        ["Zamknij"] = "Close",
        ["Anuluj"] = "Cancel",
        ["Zastosuj"] = "Apply",
        ["Ustawienia narzędzia"] = "Tool options",
        ["Bez tytułu"] = "Untitled",
        [" · przytrzymaj, aby wybrać wariant (klawiatura: Alt+↓)"] = " · hold to choose a variant (keyboard: Alt+↓)",
        ["5-kąt"] = "5-gon",
        ["6-kąt"] = "6-gon",
        ["9 wariantów"] = "9 variants",
        ["Pędzle"] = "Brushes",
        ["Adresy stron zostaną dodane po ich podaniu przez autora."] = "Web addresses will be added once the author provides them.",
        ["Aktywny: "] = "Active: ",
        ["Autor i kontakt"] = "Author and contact",
        ["BMP — białe tło"] = "BMP — white background",
        ["JPEG — białe tło"] = "JPEG — white background",
        ["PNG — przezroczystość"] = "PNG — transparency",
        ["Brak adresu — dostępne po podaniu przez autora"] = "No address yet — available once the author provides it",
        ["Brakuje pamięci. Wybierz mniejszy obraz."] = "Not enough memory. Choose a smaller image.",
        ["Build {0}"] = "Build {0}",
        ["Wersja {0}"] = "Version {0}",
        ["Cienka kreska, rozmiar do 8 px."] = "Thin line, size up to 8 px.",
        ["Dostępne w kolejnych etapach"] = "Available in later stages",
        ["Dwa palce przesuwają i powiększają płótno. Bez opcji Rysuj palcem jeden palec też przesuwa obraz. Rysik ma pierwszeństwo przed dotykiem płótna."] = "Two fingers pan and zoom the canvas. Without Draw with finger, one finger also pans the image. The pen takes priority over touch on the canvas.",
        ["Gumka czyści do koloru tła dokumentu (białego)."] = "The eraser clears to the document background colour (white).",
        ["Gumka czyści do przezroczystości."] = "The eraser clears to transparency.",
        ["Informacje o użytych komponentach są w plikach THIRD-PARTY-NOTICES.txt i licenses/ w folderze programu."] = "Third-party component information is in THIRD-PARTY-NOTICES.txt and licenses/ in the program folder.",
        ["Kodek eksportu jest niedostępny."] = "The export codec is not available.",
        ["Krzywa: końce, potem punkt wygięcia. Wielokąt: klikaj wierzchołki, Enter kończy. Escape anuluje."] = "Curve: ends first, then the bend point. Polygon: click the vertices, Enter finishes. Escape cancels.",
        ["Licencje"] = "Licences",
        ["Lokalny edytor obrazów — pędzle, figury, dotyk i rysik."] = "A local image editor — brushes, shapes, touch and pen.",
        ["Nasycenie i jasność koloru"] = "Saturation and brightness",
        ["Odcień koloru"] = "Hue",
        ["Nie można rozpoznać formatu obrazu."] = "The image format is not recognised.",
        ["Nie można wkleić obrazu."] = "The image cannot be pasted.",
        ["Nie udało się wykonać operacji"] = "The operation could not be completed",
        ["Nie zapisuj"] = "Don't save",
        ["Niezapisane zmiany"] = "Unsaved changes",
        ["Niezapisane zmiany zostaną utracone."] = "Unsaved changes will be lost.",
        ["Nieprawidłowy obraz w schowku."] = "The clipboard image is invalid.",
        ["Nowy dokument"] = "New document",
        ["Obraz jest uszkodzony lub niekompletny."] = "The image is damaged or incomplete.",
        ["Obsługiwane formaty: PNG, JPG, BMP i WebP."] = "Supported formats: PNG, JPG, BMP and WebP.",
        ["Operacja nie powiodła się. Dokument pozostał otwarty."] = "The operation failed. The document stays open.",
        ["Otwórz obraz"] = "Open image",
        ["Otwórz…"] = "Open…",
        ["Piorun"] = "Lightning",
        ["Pędzel · przeciągnij po płótnie, aby rysować"] = "Brush · drag on the canvas to draw",
        ["Podaj całkowite wymiary obrazu."] = "Enter whole image dimensions.",
        ["Podaj całkowite wymiary."] = "Enter whole dimensions.",
        ["Prostokąt"] = "Rectangle",
        ["Prostok."] = "Rect.",
        ["Przeciągnij kadr. Ciemny obszar zostanie usunięty. Enter lub Zastosuj zatwierdza, Escape anuluje."] = "Drag the crop frame. The dark area will be removed. Enter or Apply confirms, Escape cancels.",
        ["Przeciągnij piksele zaznaczenia. Puszczenie zatwierdza, Escape anuluje."] = "Drag the selected pixels. Release confirms, Escape cancels.",
        ["Przeciągnij po polu, aby ustawić nasycenie i jasność. Pasek ustawia odcień."] = "Drag over the field to set saturation and brightness. The strip sets the hue.",
        ["Przeciągnij zaznaczenie. Zmiana narzędzia zachowuje obszar; Escape usuwa zaznaczenie."] = "Drag to select. Changing tools keeps the area; Escape clears the selection.",
        ["Przezroczyste tło (domyślnie białe)"] = "Transparent background (white by default)",
        ["Rozmiar obrazu"] = "Image size",
        ["Rysowanie i wypełnianie respektują aktywne zaznaczenie."] = "Drawing and filling respect the active selection.",
        ["Schowek jest niedostępny."] = "The clipboard is not available.",
        ["Schowek nie zawiera obrazu."] = "The clipboard does not contain an image.",
        ["Skalowanie obrazu z interpolacją"] = "Resample the image with interpolation",
        ["Skopiowano do schowka"] = "Copied to the clipboard",
        ["Strona twórcy"] = "Creator website",
        ["Systemowy wybiera jasny lub ciemny motyw zgodnie z ustawieniami Windows."] = "System follows the light or dark theme chosen in Windows.",
        ["Szerokość"] = "Width",
        ["Szerokość (px)"] = "Width (px)",
        ["Wysokość"] = "Height",
        ["Wysokość (px)"] = "Height (px)",
        ["Ustawienia były uszkodzone. Przywrócono domyślne (kopia: settings.json.damaged)."] = "The settings file was damaged. Defaults were restored (copy: settings.json.damaged).",
        ["Utwórz"] = "Create",
        ["Wesprzyj projekt"] = "Support the project",
        ["Wklejono w lewym górnym rogu zaznaczenia lub płótna."] = "Pasted at the top-left of the selection or canvas.",
        ["Wpisz # i sześć cyfr, np. #399CFF."] = "Type # and six digits, e.g. #399CFF.",
        ["Wpisz tekst i ustaw podgląd kursorem na płótnie. Kliknięcie zatwierdza tekst."] = "Type text and position the preview with the cursor on the canvas. A click confirms the text.",
        ["Wybierz lokalny dysk do zapisu."] = "Choose a local drive to save to.",
        ["Wybierz plik na lokalnym dysku."] = "Choose a file on a local drive.",
        ["Wycięto do schowka"] = "Cut to the clipboard",
        ["Wymagane rozszerzenie .png."] = "The .png extension is required.",
        ["Wymiary obrazu w pikselach"] = "Image dimensions in pixels",
        ["Zachowaj proporcje"] = "Keep proportions",
        ["Zaokrągl."] = "Rounded",
        ["Zaokrąg."] = "Rounded",
        ["Zaokr."] = "Round",
        ["Wielok."] = "Poly.",
        ["{0} kształtów"] = "{0} shapes",
        ["Zapisać zmiany w obrazie?"] = "Save changes to the image?",
        ["Zapisz obraz"] = "Save image",
        ["Pędzel"] = "Brush",
        ["Ołówek"] = "Pencil",
        ["Tusz"] = "Ink",
        ["Marker"] = "Marker",
        ["Aerograf"] = "Airbrush",
        ["Kredka"] = "Crayon",
        ["Pastel"] = "Pastel",
        ["Akwarela"] = "Watercolor",
        ["Kaligrafia"] = "Calligraphy",
        ["Gumka"] = "Eraser",
        ["Wiadro"] = "Bucket",
        ["Pipeta"] = "Eyedropper",
        ["Figury"] = "Shapes",
        ["Zaznaczanie"] = "Select",
        ["Kadrowanie"] = "Crop",
        ["Przesuwanie"] = "Move",
        ["Zaokrąglony prostokąt"] = "Rounded rectangle",
        ["Trójkąt"] = "Triangle",
        ["Strzałka"] = "Arrow",
        ["Krzyżyk"] = "Cross",
        ["Sześciokąt"] = "Hexagon",
        ["Pięciokąt"] = "Pentagon",
        ["Błyskawica"] = "Lightning",
        ["Wielokąt"] = "Polygon",
        ["Krzywa"] = "Curve",
        ["Okrągły, równy ślad. Krycie jest nakładane raz na całe pociągnięcie."] = "Round, even stroke. Opacity is applied once across the whole stroke.",
        ["Ślad pióra: cienko w górę, pełniej w dół, z delikatnym początkiem i płynną zmianą grubości."] = "Pen stroke: thin going up, fuller going down, with a gentle start and smooth thickness changes.",
        ["Półprzezroczysta, ścięta końcówka. Kolejne pociągnięcia przyciemniają kolor."] = "Translucent, chisel tip. Overlapping strokes darken the colour.",
        ["Miękka mgiełka z drobnym rozpryskiem. Krycie reguluje siłę koloru; przytrzymanie go zagęszcza."] = "Soft mist with fine spray. Opacity sets the colour strength; holding it builds density.",
        ["Ziarnisty, twardszy ślad z prześwitami faktury papieru."] = "Grainy, firmer stroke with gaps that show the paper texture.",
        ["Miękki, szeroki ślad o nieregularnym ziarnie i delikatnych brzegach."] = "Soft, wide stroke with irregular grain and delicate edges.",
        ["Lekkie, przezroczyste plamy z ciemniejszym brzegiem. Uproszczony efekt bez symulacji wody."] = "Light, translucent washes with a darker edge. A simplified effect without water simulation.",
        ["Płaska stalówka pod kątem 45°. Szerokość śladu zależy od kierunku ruchu."] = "Flat nib at 45°. The stroke width depends on the direction of movement.",
        ["Wielokąt wymaga punktów."] = "The polygon needs points.",
        ["Zakres 10–150%"] = "Range 10–150%",
        ["Wypełnienie"] = "Fill",
        ["Lokalny edytor obrazów"] = "A local image editor",
        ["Paleta własna jest pełna (maks. {0} kolorów)."] = "The custom palette is full (up to {0} colours).",
        ["Przywrócono domyślne ustawienia: {0}"] = "Default settings restored: {0}",
        ["Przywróć ustawienia narzędzia"] = "Restore tool settings",
        ["Przywróć domyślne"] = "Restore defaults",
        ["Ustaw jako kolor pomocniczy"] = "Set as secondary colour",
        ["Usuń z palety"] = "Remove from palette",
        ["Dodaj kolor do palety własnej"] = "Add colour to custom palette",
        ["Zamień kolory (X)"] = "Swap colours (X)",
        ["Kolor pomocniczy (prawy przycisk myszy)"] = "Secondary colour (right mouse button)",
        ["Kolor główny (lewy przycisk myszy)"] = "Primary colour (left mouse button)",
        ["Ostatnio używane"] = "Recently used",
        ["Paleta własna"] = "Custom palette",
        ["Paleta domyślna"] = "Default palette",
        ["Pełna paleta kolorów"] = "Full colour palette",
        ["Szybka paleta"] = "Quick palette",
    };
}

/// <summary>Observable translated text bound from XAML through <c>{loc:L Key}</c>.</summary>
public sealed class LocText(string key) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Key { get; } = key;
    public string Value => Localizer.Translate(Key);
    internal void Refresh() => PropertyChanged?.Invoke(this, new(nameof(Value)));
}
