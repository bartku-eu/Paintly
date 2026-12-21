# Zrzuty ekranu Paintly 0.2.0-beta.1

Zrzuty wygenerowano z rzeczywistych kontrolek Avalonia w trybie **headless**:

```powershell
dotnet run --project tests/Paintly.Tests -c Release -- --screenshot
```

Obrazy przedstawiają zawartość aplikacji bez systemowej ramki okna. Skala to 1×; rzeczywisty wygląd na Surface zależy od skalowania Windows (DPI). Nie są to makiety graficzne.

## Główne okno — motyw ciemny

![Główne okno Paintly w ciemnym motywie](screenshots/main-dark.png)

Widoczne: płaski pasek narzędzi z oznaczeniem grup w prawym dolnym rogu, panel ustawień, paleta 24 kolorów z przyciskiem dowolnego koloru na końcu oraz stopka z wymiarem i zoomem.

## Główne okno — motyw jasny

![Główne okno Paintly w jasnym motywie](screenshots/main-light.png)

## Układ kompaktowy

![Kompaktowy układ Paintly](screenshots/main-compact.png)

W wąskim oknie etykiety narzędzi są ukryte, ikony są wyśrodkowane, a ustawienia otwierają się osobnym oknem.

## Ustawienia narzędzia

![Ustawienia narzędzia](screenshots/settings.png)

![Sekcja koloru i operacji obrazu](screenshots/settings-color.png)

## Wybór dowolnego koloru

![Dialog wyboru koloru](screenshots/color-picker.png)

Pole nasycenia i jasności, pasek odcienia, szybka paleta, podgląd i pole HEX. Picker otwiera się z końca dolnej palety oraz przyciskiem **Wybierz kolor…** w ustawieniach.

## Warianty pędzla

![Panel wariantów pędzla](screenshots/brushes-dark.png)

Panel otwierany przez przytrzymanie aktywnego pędzla. Siatka 3×3, półprzezroczyste tło, cień i podświetlenie aktywnego wariantu.
