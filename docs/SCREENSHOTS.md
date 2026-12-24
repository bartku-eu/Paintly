# Zrzuty ekranu Paintly — Beta (Build 261224006)

Zrzuty wygenerowano z rzeczywistych kontrolek Avalonia w trybie **headless**:

```powershell
dotnet run --project tests/Paintly.Tests -c Release -- --screenshot
```

Obrazy przedstawiają zawartość aplikacji bez systemowej ramki okna. Skala to 1×; rzeczywisty wygląd na Surface zależy od skalowania Windows (DPI). Nie są to makiety graficzne.

## Główne okno — motyw ciemny

![Główne okno Paintly w ciemnym motywie](screenshots/main-dark.png)

Widoczne: zwinięte belki, ikonowe przyciski plików, panel narzędzi jako karta (tylko aktywne narzędzie ma tło), lista akcji obrazu pod narzędziami, panel ustawień narzędzia oraz stopka z paletą podstawowych kolorów, przyciskiem pełnej palety, przełącznikiem panelu i zoomem.

## Główne okno — motyw jasny

![Główne okno Paintly w jasnym motywie](screenshots/main-light.png)

## Układ kompaktowy

![Kompaktowy układ Paintly](screenshots/main-compact.png)

W wąskim oknie etykiety narzędzi są ukryte, ikony są wyśrodkowane, a ustawienia otwierają się osobnym oknem.

## Ustawienia narzędzia

![Ustawienia narzędzia](screenshots/settings.png)

## Ustawienia aplikacji (popup)

![Ustawienia aplikacji](screenshots/settings-popup.png)

## Wybór dowolnego koloru

![Dialog wyboru koloru](screenshots/color-picker.png)

Pole nasycenia i jasności, pasek odcienia, szybka paleta, podgląd i pole HEX. Picker otwiera się z końca dolnej palety oraz przyciskiem **Wybierz kolor…** w ustawieniach.

## Warianty pędzla

![Panel wariantów pędzla](screenshots/brushes-dark.png)

Panel otwierany przez przytrzymanie aktywnego pędzla (11 wariantów, w tym Pióro wieczne, Węgiel i Pędzel olejny).
