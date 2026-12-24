# Zrzuty ekranu Paintly — Beta (Build 261224057)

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

## Edytowalne pole tekstowe (narzędzie Tekst)

![Edytowalne pole tekstowe z ramką i uchwytami](screenshots/cursor-text.png)

Kliknięcie płótna od razu tworzy pole tekstowe i włącza pisanie na płótnie. Ramka z czterema uchwytami służy tylko do edycji i zmiany rozmiaru (tekst zawija się do szerokości); po zatwierdzeniu zostaje sam tekst. Nad polem nie ma krzyżyka ani ikony narzędzia.

## Narzędzie Kursor

![Pole tekstowe zaznaczone narzędziem Kursor](screenshots/text-kursor.png)

Kursor (skrót V) nic nie rysuje: kliknięcie pola wznawia edycję, przeciągnięcie za ramkę przesuwa pole, uchwyty zmieniają rozmiar, Delete usuwa zaznaczone pole, a Escape kończy edycję. Prawy panel pokazuje ustawienia tekstu działające na żywo na aktywnym polu.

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
