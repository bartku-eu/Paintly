# Zrzuty ekranu Paintly — Beta (Build 261224079)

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

## Układ kompaktowy i slim prawy pasek

![Kompaktowy układ Paintly z slim prawym paskiem](screenshots/main-compact-slim.png)

W trybie kompaktowym oba paski są wąskie: lewy (44 px) pokazuje same ikony narzędzi, a prawy (44 px) — pionowe suwaki i przełączniki ustawień aktywnego narzędzia. Prawy pasek można ukryć przyciskiem w stopce; wtedy ustawienia otwiera awaryjny przycisk popupu w stopce.

![Slim prawy pasek — jasny motyw](screenshots/main-slim.png)

![Slim prawy pasek — ciemny motyw](screenshots/main-slim-dark.png)

Suwaki pionowe działają myszą, rysikiem, palcem, kółkiem i klawiaturą. Ikona, podpis, aktualna wartość i pasek każdego suwaka leżą na jednej osi; nad paskiem jest większy odstęp, a kolejne grupy są wyraźnie rozdzielone. Karta paska ma wysokość dopasowaną do liczby ustawień narzędzia (z przewijaniem tylko przy bardzo niskim oknie), a nie pusty fragment na dole. Pędzle mają Rozmiar, Krycie i Stabilizację, Wiadro — Krycie i Tolerancję.

![Slim pasek narzędzia Figury](screenshots/slim-shapes.png)

Figury: Rozmiar, Krycie, przycisk aktualnej figury otwierający siatkę kształtów oraz przełącznik wypełnienia.

![Siatka kształtów otwierana z prawego paska](screenshots/slim-shapes-flyout.png)

![Slim pasek tekstu z flyoutem czcionki](screenshots/slim-text.png)

Tekst i Kursor: przycisk `Aa` otwiera flyout z czcionką i dokładnym rozmiarem, a na pasku są pionowy rozmiar czcionki, `B`, `I` i Krycie. Zaznaczanie pokazuje lasso i kadrowanie, Kadrowanie — zatwierdź/anuluj, Przesuwanie — przełącznik kanału Alpha. Pipeta nie ma parametrów, więc zostaje przycisk pomocy `?` z opisem narzędzia.

![Flyout czcionki z prawego paska](screenshots/slim-font-flyout.png)

![Kompaktowy układ z ukrytym prawym paskiem](screenshots/main-compact.png)

Po ukryciu prawego paska w stopce pojawia się przycisk otwierający pełne parametry narzędzia w osobnym oknie.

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
