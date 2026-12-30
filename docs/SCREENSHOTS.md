# Zrzuty ekranu Paintly — RC (Build 261230031)

Zrzuty wygenerowano z rzeczywistych kontrolek Avalonia w trybie **headless**:

```powershell
dotnet run --project tests/Paintly.Tests -c Release --no-build -- --screenshot
```

Obrazy przedstawiają zawartość aplikacji bez systemowej ramki okna. Skala to 1×; rzeczywisty wygląd na Surface zależy od skalowania Windows (DPI). Nie są to makiety graficzne.

## Główne okno — motyw ciemny

![Główne okno Paintly w ciemnym motywie](screenshots/main-dark.png)

Widoczne: belka tytułu i stopka po 36 DIP, nazwa dokumentu w belce po marce `Paintly` (z akcentową kropką przy niezapisanych zmianach), jednolite ikony 16 DIP (akcje belki głównej, paski boczne i wybrane kontrole stopki; logo 24 DIP), przyciski belki głównej 32 DIP, panel narzędzi jako karta (tylko aktywne narzędzie ma tło), lista akcji obrazu pod narzędziami, panel ustawień narzędzia oraz stopka z paletą podstawowych kolorów, przyciskiem pełnej palety, ikoną dopasowania obrazu, przełącznikiem panelu i zoomem. Nad płótnem nie ma już osobnego paska z tytułem i przyciskiem „Cały obraz”.

## Główne okno — motyw jasny

![Główne okno Paintly w jasnym motywie](screenshots/main-light.png)

## Układ kompaktowy i slim prawy pasek

![Kompaktowy układ Paintly z slim prawym paskiem](screenshots/main-compact-slim.png)

W trybie kompaktowym oba paski mają 48 DIP szerokości (1 DIP obramowania + 5 DIP paddingu + 36 DIP na treść): lewy pokazuje same ikony narzędzi w kwadratowych przyciskach 36 × 36 DIP, a prawy — pionowe suwaki 32 DIP i przełączniki 36 × 36 DIP ustawień aktywnego narzędzia. Ikony w obu paskach (slim i standard) mają wspólną skalę 16 DIP, tak jak ikony belki głównej. Pasek plików w belce tytułu pozostaje widoczny. Prawy pasek można ukryć przyciskiem w stopce; wtedy ustawienia otwiera awaryjny przycisk popupu w stopce, a dopasowanie obrazu pozostaje pod ikoną „Cały obraz” obok zoomu.

![Slim prawy pasek — jasny motyw](screenshots/main-slim.png)

![Slim prawy pasek — ciemny motyw](screenshots/main-slim-dark.png)

Suwaki pionowe działają myszą, rysikiem, palcem, kółkiem i klawiaturą. Ikona, aktualna wartość i pasek każdego suwaka leżą na jednej osi; nad paskiem jest większy odstęp, a kolejne grupy są wyraźnie rozdzielone. Zamiast drobnych podpisów zostały ikony i tooltipy po najechaniu. Karta paska ma wysokość dopasowaną do liczby ustawień narzędzia (z przewijaniem tylko przy bardzo niskim oknie), a nie pusty fragment na dole. Pędzle mają Rozmiar, Krycie i Stabilizację, Wiadro — Krycie i Tolerancję.

![Slim pasek narzędzia Figury](screenshots/slim-shapes.png)

Figury: Rozmiar, Krycie i przełącznik wypełnienia. Wybór kształtu pozostał wyłącznie w menu przytrzymania narzędzia Figury na lewym pasku — prawy panel go nie powiela.

![Siatka kształtów otwierana z lewego paska](screenshots/slim-shapes-flyout.png)

Siatka kształtów pokazuje wyłącznie ikony na kwadratowych kafelkach 46 × 46 DIP (ikona 22 DIP); nazwa kształtu jest dostępna w tooltipie i nazwie dostępności, a wybrany kafelek ma akcentowe tło.

![Slim pasek tekstu z flyoutem czcionki](screenshots/slim-text.png)

Tekst: przycisk `Aa` otwiera flyout z czcionką i dokładnym rozmiarem, a na pasku są pionowy rozmiar czcionki, `B`, `I` i Krycie. Kursor pokazuje te kontrolki tylko wtedy, gdy jakieś pole tekstowe jest zaznaczone. Zaznaczanie pokazuje lasso, przełącznik „Tło przezroczyste (przenoś tylko elementy)” i kadrowanie; Przesuwanie — ten sam przełącznik tła; Kadrowanie — zatwierdź/anuluj. Pipeta nie ma parametrów, więc zostaje przycisk pomocy `?` z opisem narzędzia.

![Slim pasek magicznej różdżki](screenshots/slim-wand.png)

Magiczna różdżka (skrót `W`): suwak tolerancji i przełącznik „Tylko przyległe piksele”. Kliknięcie zaznacza obszar podobnego koloru; `Shift` dodaje, `Ctrl` odejmuje, `Escape` czyści zaznaczenie.

![Flyout czcionki z prawego paska](screenshots/slim-font-flyout.png)

![Kompaktowy układ z ukrytym prawym paskiem](screenshots/main-compact.png)

Po ukryciu prawego paska w stopce pojawia się przycisk otwierający pełne parametry narzędzia w osobnym oknie.

## Edytowalne pole tekstowe (narzędzie Tekst)

![Edytowalne pole tekstowe z ramką i uchwytami](screenshots/cursor-text.png)

Kliknięcie płótna od razu tworzy pole tekstowe i włącza pisanie na płótnie. Pola ma delikatną, przerywaną ramkę z czterema uchwytami służącymi tylko do edycji i zmiany rozmiaru (tekst zawija się do szerokości); po zatwierdzeniu zostaje sam tekst. Nad polem nie ma krzyżyka ani ikony narzędzia.

## Narzędzie Kursor

![Pole tekstowe zaznaczone narzędziem Kursor](screenshots/text-kursor.png)

Kursor (skrót V) nic nie rysuje: kliknięcie pola wznawia edycję, przeciągnięcie za ramkę przesuwa pole, uchwyty zmieniają rozmiar, Delete usuwa zaznaczone pole, a Escape kończy edycję. Prawy panel pokazuje ustawienia tekstu dopiero, gdy jakieś pole jest zaznaczone; wtedy działają na żywo na aktywnym polu, a po odznaczeniu znikają.

## O programie (RC)

![Szeroki panel O programie w jasnym motywie](screenshots/about.png)

![Szeroki panel O programie w ciemnym motywie](screenshots/about-dark.png)

![Wąski panel O programie z układem pionowym](screenshots/about-narrow.png)

Panel używa jednej karty z separatorem: po lewej logo, nazwa, opis oraz osobne pola **Wersja** (`RC`) i **Build** (z `AppInfo`), po prawej twórca **BARTKU.EU**, aktywne linki `bartku.eu` i `github.bartku.eu` oraz nieaktywne sloty **Facebook** i **X** z dopiskiem `wkrótce`. Copyright `© 2026 BARTKU.EU` jest przypięty do dołu panelu twórcy, a informacja o licencjach pozostaje pod kartą. Poniżej 560 DIP panel przechodzi w układ pionowy. Logo i ikona są ładowane z folderu `assets/` paczki.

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
