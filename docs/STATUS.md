# Stan projektu Paintly

Aktualizacja 01.01.2027.

## Obecny stan

Projekt jest w fazie **RC**. Aktualny **Build ID: 270101015** (`RC · Build 270101015`); wersje `0.x` nie są używane przed RTM. Domyślna faza w `Paintly.csproj`, `tools/Build.ps1` i `tools/Publish-Windows.ps1` to `RC`; Build ID jest przydzielany przez `build-state.json`.

- dokumenty standardu w katalogu głównym: `AGENTS.md`, `Project.md`, `Release.md`, `Structure.md`, `Github.md`, `Design.md`, `Environment.md`, `profiles/avalonia.md`;
- assety w `assets/` (`icons/paintly.ico`, `images/logo.png`, `icon.png` dla OpenCode);
- skrypty i materiały pakowania w `tools/` (`Build.ps1`, `Publish-Windows.ps1`, `Publish-RC.ps1`, `packaging/START.txt` z obsługą wariantów i `packaging/Write-StartInfo.ps1`);
- testy w `tests/Paintly.Tests`;
- testowe paczki rozwojowe w `artifacts/`: `Paintly-RC-270101015`, `Paintly-RC-270101014` i `Paintly-RC-270101013` (aktualna plus dwie poprzednie); nie są wydaniami;
- finalna paczka RC w `Releases/Paintly-RC-270101015/`: foldery `windows-x64-fd` i `windows-x64-sc` oraz dwa ZIP-y:
  - `Paintly-RC-270101015-windows-x64-framework-dependent-requires-dotnet-10.zip` (11,1 MiB, 45 plików, wymaga .NET Runtime 10.0 x64),
  - `Paintly-RC-270101015-windows-x64-self-contained-includes-dotnet-10.zip` (45,0 MiB, 232 pliki, zawiera runtime .NET 10);
- poprzednia paczka RC pozostała w `Releases/Paintly-RC-261230034/`;
- repozytorium GitHub `bartku-eu/Paintly` jest **publiczne**, a paczki ZIP bieżącego buildu są opublikowane jako **GitHub Release `rc-270101015`** (pre-release, faza RC);
- EXE, biblioteki i pliki runtime w katalogu głównym paczki, branding w `assets/`, instrukcja, notices i licencje obok; skrót `Paintly.lnk` powstaje na Windows, na Linux jest pomijany i opisany w `START.txt`.

Szczegóły układu i świadomych odstępstw: [Project.md](../Project.md) §5.6 i §15.

## Weryfikacja RC — Build 270101015

- `tools/Publish-RC.ps1`: kompilacja Release **0 błędów, 0 ostrzeżeń**; pełny zestaw testów, w tym izolowany proces UI: `ALL CHECKS PASSED`, `UI CHECKS PASSED`.
- `windows-x64-fd`: 45 plików, 27,9 MB; `Paintly.runtimeconfig.json` wskazuje `Microsoft.NETCore.App` 10.0.0; brak plików coreclr/hostfxr/hostpolicy/System.Private.CoreLib; wymaga .NET Runtime 10.0 x64.
- `windows-x64-sc`: 232 pliki, 104,6 MB; zawiera runtime .NET 10 (`includedFrameworks` 10.0.15); nie wymaga zewnętrznego .NET Runtime.
- Oba warianty: `Paintly.exe` (PE x64), zasoby `assets/icons/paintly.ico` i `assets/images/logo.png`, `START.txt` z `RC Build 270101015` i trybem publikacji, `THIRD-PARTY-NOTICES.txt`, `licenses/`; brak `App/`, brak `.pdb`.
- ZIP-y zawierają folder najwyższego poziomu z nazwą wariantu, 45 / 232 pliki, bez `.pdb` i `App/`; SHA-256:
  - fd: `d1bf3869249e5fbe390459eaac5418ea24432a53819624792161d6b02cc406fd`
  - sc: `e398ca9b9e15a4f56d48d51c3533e3f8a05b5c7a15f9c8a25c7b1b077d291d0d`
- Optymalizacje rysowania z tej serii: kafelkowy podgląd pędzla, kafelkowy cache tła w rozdzielczości ekranu aktualizowany tylko w miejscu kreski, szybsze kopiowanie bitmap, niskolatencyjny renderer Windows `AngleEgl + LowLatencyDxgiSwapChain` z fallbackiem.
- Panel „O programie” według `Design.md` §5.7: karta dwupanelowa, osobne pola Wersja/Build z `AppInfo`, układ szeroki/wąski (<560 DIP), aktywne linki **Strona internetowa** i **GitHub**, nieaktywne sloty **Facebook**/**X** z `wkrótce`/`Coming soon`, copyright, licencje pod kartą, zamykanie tylko X w belce, dialog `760 × 440`.
- Dialog „Niezapisane zmiany” dopasowany do treści (`440 × 206`). Pięć dolnych akcji (`railUtility`) nie dostaje ramki ani wyszarzenia pod modalem; różdżka ma czytelną białą ikonę na niebieskim tle.
- Odświeżone zrzuty headless w `docs/screenshots/` (`about.png`, `about-dark.png`, `about-narrow.png`, `slim-wand.png` pokazują `Build 270101015`).
- **Weryfikacja na fizycznym Windows:** właściciel testował iteracje diagnostyczne na Surface Go 2 (rysik + mysz); końcowe potwierdzenie obu wariantów paczki `270101015` na Windows 11 nadal jest wymagane. Brak instalatora, podpisu cyfrowego i auto-update.

## Otwarte punkty przed RTM

1. Właściciel potwierdza start i podstawowe funkcje opublikowanej paczki `rc-270101015` na Windows 11.
2. Próby sprzętowe Surface Go 2 według [SURFACE-TESTS.md](SURFACE-TESTS.md).
3. Decyzja o zakresie RTM i instalatorach (`.exe`/`.msi`) oraz ewentualnym pakiecie Linux.
4. Kolejne wydania GitHub i finalny RTM dopiero po wyraźnym zleceniu właściciela.

Świadome odstępstwa projektowe: większe okno, belki 36 DIP, kompaktowe paski slim 48 DIP i wspólna skala ikon 16 DIP; szczegóły w `Project.md`.

## Historia

- Etapy 1–4 i poprawki 3.1 zaakceptowane; commity `436e892` i `28852af`.
- Etap 5: nacisk rysika, dotyk, gesty i odrzucanie dłoni.
- Etap 6 / 0.1.1: stabilizacja, szybsze wiadro, BMP, poprawki kontrolek, Cały obraz, HEX, szybkie kreski.
- Pierwsza aktualizacja / 0.1.2: opóźnienie śladu, odświeżenie UI, paleta 24 kolorów i wizualny picker.
- 05.12.2026: nowe ikony, porządkowanie, przebudowa do standardu i wersja 0.2.0-beta.1.

## Zasada publikacji

Zmiany pozostają lokalne do akceptacji etapu. Po akceptacji właściciela należy sprawdzić `git status` i diff, utworzyć commit opisujący etap, wykonać push do prywatnego repozytorium i zweryfikować wynik. Dopiero potem rozpoczyna się następny etap. Osobne polecenie właściciela o zapisie na GitHub również upoważnia do publikacji.


## Historia incydentu core dump (21–24.12.2026)

- 21–22.12.2026 w katalogu głównym powstawały pliki `core.<pid>` (32 pliki, ~8,3 GB) przy iteracyjnych uruchomieniach testów.
- Przyczyna ustalona bez backtrace: nieudane przebiegi testów kończyły się nieobsłużonym wyjątkiem (`Unhandled exception`) → `abort()` (SIGABRT, kod 134), a `ulimit -c` był `unlimited` i `core_pattern=core`. Pełny zestaw uruchamia proces główny + proces `--ui`, więc nieudany przebieg zostawiał parę dumpów. Udane przebiegi (również z `--screenshot`) nie tworzą `core.*`.
- 24.12.2026: `tests/Paintly.Tests/Program.cs` ustawia `RLIMIT_CORE=0` (z wyjątkiem jawnego `PAINTLY_ALLOW_CORE=1` do diagnostyki poza repo), usunięto zaległe dumpy; skrypty budujące korzystają z `--no-build` po kompilacji. Pełny zestaw i tryby `--ui`, `--screenshot`, `--brush-sheet`, `--performance` przechodzą bez powstawania `core.*`.

## Historia zmian nazewnictwa (24.12.2026)

- Wprowadzono Build ID `YYMMDDNNN` i `build-state.json`; `tools/Build.ps1` alokuje ID przed kompilacją, buduje z `/p:BuildId` i `/p:Phase` oraz aktualizuje lokalną kopię w `artifacts/Paintly-Beta-<BuildID>/`. Pierwsze nieudane kompilacje zużyły ID 261224001–261224003; pierwszy poprawny build to 261224004, finalny wówczas 261224079.
- About pokazuje `Beta` i `Build <BuildID>`.
- Kursor w stylu GIMP: ukryty kursor systemowy nad płótnem, własny wskaźnik rysowany wektorowo (okrąg grubości narzędzia + kropka środka dla narzędzi pędzlowych, krzyżyk + kropka dla pozostałych, mała ikona narzędzia w prawym dolnym rogu; uwzględnia zoom, rozmiar i limit Ołówka 8 px).
- Narzędzie Tekst: kliknięcie płótna tworzy edytowalne pole tekstowe i od razu włącza pisanie na płótnie (natywny edytor z kursorem, zaznaczaniem i polskimi znakami). Pole ma ramkę z 4 uchwytami, zawija tekst do szerokości i rośnie w wysokości; kliknięcie poza polem lub zmiana narzędzia zatwierdza tekst (puste pole jest usuwane), a ramka znika. Zapis/eksport oraz operacje obrazu (obrót, odbicie, zmiana rozmiaru, kadrowanie) wypalają tekst do bitmapy; Undo/Redo przywraca edytowalne pole.
- Nowe narzędzie Kursor (skrót V): nic nie rysuje. Kliknięcie istniejącego pola tekstowego wznawia edycję, przeciągnięcie za ramkę przesuwa pole, uchwyty zmieniają rozmiar, Delete/Backspace usuwa zaznaczone pole, Escape kończy edycję, kliknięcie poza odznacza. Prawy panel pokazuje ustawienia tekstu (czcionka, rozmiar, B/I, krycie, kolor) tylko wtedy, gdy jakieś pole jest zaznaczone; wtedy działają na żywo na aktywnym polu, a po odznaczeniu znikają.
- Kursor nad narzędziami Tekst i Kursor nie ma krzyżyka ani ikony narzędzia — widoczny jest tylko edytor/pole tekstowe z ramką i uchwytami. W trybie tekstu pojedynczy palec tworzy/edytuje pole (nie przesuwa płótna), a dwa palce nadal przesuwają i skalują widok.
- Edytor tekstu: migający kursor ma kolor tekstu (pełne krycie), więc nie jest biały na jasnym płótnie i nie zasłania ostatniej litery. Narożniki ramki pokazują ukośne kursory zmiany rozmiaru (`↖↘` / `↗↙`), a krawędzie — czterokierunkowy kursor przesuwania.
- Dodano: kolory specjalne (złoty z brokatem, tęcza/gradient), paletę 48 kolorów, okrągłe kafelki szybkiej palety, opcję kanału Alpha w przesuwaniu, okrągłe ikony kursora zgodne z paskiem, popup ustawień pod zębatką, niższe belki, ikonowe przyciski plików, listę akcji obrazu w sidebarze, wyśrodkowany nagłówek „Narzędzia”.

- Ikony paska plików (Nowy, Otwórz, Zapisz, Cofnij, Ponów) przerysowane w jednym układzie 24×24 i centrowane w przyciskach. Otwórz to teraz klasyczny otwarty folder z wyraźnym uchem i uchyloną przednią klapką, tej samej wysokości co Nowy/Zapisz (20 px) i na wspólnej linii pionowej pośrodku belki tytułu.
- Prawy pasek ustawień ma wariant slim w trybie kompaktowym, o karcie tej samej szerokości co lewy pasek (58 px) i takim samym odstępie od krawędzi okna. Pokazuje pionowe suwaki z ikoną i wartością (Rozmiar, Krycie, Stabilizacja, Tolerancja, rozmiar czcionki, tolerancja różdżki), przełączniki (wypełnienie, B/I, lasso, tło przezroczyste, przyległość różdżki) oraz przycisk pomocy z opisem narzędzia. Nie ma drobnych podpisów — są tooltipy; wybór figury pozostał tylko w menu przytrzymania na lewym pasku. Tekst/Kursor otwierają flyout czcionki (`Aa`) z dokładnym rozmiarem. Suwaki obsługują mysz, rysik, dotyk, kółko i klawiaturę. Prawy slim jest domyślnie widoczny w trybie kompaktowym i wyłączany przyciskiem w stopce; wtedy parametry otwiera awaryjny popup.
- Slim prawy pasek dopracowany po uwagach: własny pionowy suwak (`SlimSlider`) rysuje tor, wypełnienie i uchwyt dokładnie na osi kontrolki, więc ikona, podpis, wartość i pasek są w jednej linii. Zwiększono odstępy między ikoną a paskiem i między grupami, dodano krótkie podpisy pod każdą kontrolką oraz czytelniejsze ikony (średnica, kropla, fala stabilizacji, przenikające się koła tolerancji, lasso, kadr, alpha, reset). Karta slim ma wysokość treści (nie pełnej wysokości) z ograniczeniem do dostępnego miejsca i przewijaniem tylko w razie potrzeby. W lewym pasku ostatnie pięć akcji obrazu (rozmiar, obroty, odbicia) ma ikony w jednej kolumnie z resztą narzędzi — także w wersji pełnej i slim.

## Aktualizacja funkcji (25.12.2026, Beta · Build 261225025)

- Figury: usunięto powielony wybór kształtu z prawego panelu (pełnego i slim). Kształt wybiera się wyłącznie przez przytrzymanie narzędzia Figury na lewym pasku; w prawym panelu zostały Rozmiar, Krycie i Wypełnienie.
- Pipeta i Wiadro: prawy przycisk myszy używa koloru pomocniczego — Pipeta próbkuje nim do koloru pomocniczego (nie zmieniając głównego), Wiadro wypełnia kolorem pomocniczym. Lewy przycisk działa jak dotychczas.
- Przenoszenie zaznaczenia: opcja „Tło przezroczyste (przenoś tylko elementy)” jest domyślnie włączona i dostępna w Zaznaczaniu oraz Przesuwaniu. Pomija w pełni przezroczyste piksele oraz kolor pomocniczy (domyślnie biały; tło zmienia się, próbkując je Pipetą prawym przyciskiem), a w miejscu źródłowym przywraca tło. Podgląd przeciągania i Undo obejmują całą operację.
- Pola tekstowe: ramka aktywna i podświetlana jest teraz delikatna, przerywana (ciemny spód + cienka jasna kreska), z mniejszymi pełnymi uchwytami narożnymi.
- Obrót 90°/180° i odbicia: gdy istnieje zaznaczenie, transformują tylko zaznaczone piksele (obrót wokół środka zaznaczenia, z aktualizacją jego obszaru); tekst w zaznaczeniu jest wypalany, a tekst poza zaznaczeniem zostaje edytowalny. Undo przywraca stan sprzed operacji.
- Prawy sidebar: karta ma taką samą szerokość i odstęp od krawędzi jak lewy pasek (184 px w trybie pełnym, 58 px w kompaktowym), ikony slim mają 20 px jak kompaktowy lewy pasek. Usunięto podpisy slim (zostały ikony, wartości i tooltipy). Belka plików (Nowy/Otwórz/Zapisz/Cofnij/Ponów) jest widoczna także w trybie kompaktowym.
- Narzędzie Kursor: ustawienia tekstu (czcionka, rozmiar, B/I, krycie) pokazują się tylko wtedy, gdy jakieś pole tekstowe jest zaznaczone; wcześniej były widoczne zawsze i sugerowały zmianę ustawień pędzla.
- Nowa Magiczna różdżka (skrót `W`, ikona na lewym pasku): zaznacza przyległy obszar podobnego koloru w zakresie tolerancji (próbkowanie na złożonym obrazie z tekstem), z opcją „Tylko przyległe piksele” (domyślnie włączona). `Shift` dodaje do zaznaczenia, `Ctrl` odejmuje, zwykły klik zastępuje, `Escape` czyści. Zaznaczenie działa z rysowaniem, wypełnianiem, kopiowaniem, usuwaniem, kadrowaniem, przenoszeniem i transformacjami.
- Testy: dodano `FeatureChecks` (maski z dziurami, różdżka, Pipeta/Wiadro prawym przyciskiem, przenoszenie z kluczem tła, transformacje zaznaczenia, tekst w/poza zaznaczeniem) oraz testy UI (widoczność belki plików w kompakcie, równe szerokości i odstępy pasków, brak podpisów i powielonego wyboru figury, skala ikon, prawy klik Pipety/Wiadra). Build 261225025: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED` i `UI CHECKS PASSED`; zaktualizowane zrzuty headless.

## Dostrojenie UI (29.12.2026, Beta · Build 261229002)

- Główna belka (pasek tytułu okna) ma 36 DIP zamiast 42 DIP. Przyciski plików i ustawień mają 32 DIP, przyciski okna 32 DIP wysokości, padding ikon 0 i wspólną oś pionową — nic nie jest ucinane. Pasek stopki i okna dialogowe pozostały bez zmian wymiarów.
- Karty z klasy `panel` mają promień 10 DIP i standardowy padding 16 DIP. Panele boczne zachowują stałe szerokości (58/184 DIP) i nadpisanie paddingu 6 DIP, więc zawartość się nie przesuwa.
- `Project.md` zaktualizowany: usunięto nieaktualne 52 DIP i opisano aktualną belkę 36 DIP. Testy UI sprawdzają wysokość belki, 32 DIP przycisków bez przycięcia, wspólną oś ikon, nowy promień/padding kart oraz nadpisania paneli bocznych.
- Build 261229002: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`; odświeżone zrzuty headless.

## Ujednolicenie ikon belki głównej (29.12.2026, Beta · Build 261229006)

- Wdrożono wariant A z mockupu `docs/mockups/titlebar-icons-mockup.png`: wszystkie ikony akcji na belce głównej mają jednakowy optyczny rozmiar 16 DIP (Nowy, Otwórz, Zapisz, Cofnij, Ponów, Ustawienia, Minimalizuj, Maksymalizuj, Zamknij), a logo zmniejszono z 28 do 24 DIP. Przyciski pozostały 32 × 32 DIP w belce 36 DIP.
- Testy UI sprawdzają nowe rozmiary kontenerów ikon (18 DIP dla większości plików, 16 DIP dla Otwartego, 14 DIP dla Ustawień i kontrolek okna, 13 DIP linii minimalizacji, 24 DIP logo) oraz wspólną oś i brak przycięcia.
- Build 261229006: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`; odświeżone zrzuty headless i dokumentacja.

## Zwężenie pasków slim, wspólne ikony 16 DIP i stopka 36 DIP (30.12.2026, Beta · Build 261230008)

- Lewy i prawy pasek w wersji standardowej oraz slim używają teraz wspólnej skali ikon **16 DIP** — takiej samej jak ikony akcji w 36 DIP belce głównej. Dotyczy to narzędzi, akcji obrazu, suwaków/ikon ustawień slim i przycisku czcionki `Aa`; domyślna ikona `IconButton` również ma 16 DIP.
- Panele slim w trybie kompaktowym mają **36 DIP szerokości** (1 DIP obramowania + 2 DIP paddingu + 30 DIP treści) zamiast 58 DIP. Lewy pasek narzędzi ma 30 DIP szerokości wewnętrznej, kwadratowe przyciski 30 × 30 DIP (aktywny kafel 28 × 28 DIP z wcięciem), akcje obrazu 30 × 30 DIP. Prawy pasek ma przyciski/przełączniki 30 × 30 DIP i pionowe suwaki 28 DIP szerokości; wartości liczbowe mieszczą się w kolumnie, a podpisy zastępują tooltipy. Tryb pełny zachowuje karty 184 DIP i padding 6 DIP.
- Ikona magicznej różdżki została przerysowana: zamiast kwadratowej główki ma czteroramienną gwiazdę na ukośnym trzonku z iskrami (ta sama ścieżka w lewym pasku i w podglądzie suwaka tolerancji).
- Dolna belka ma **36 DIP wysokości** analogicznie do górnej: przyciski zamiany kolorów, parametry narzędzia i ukrywania panelu mają 32 × 32 DIP z ikonami 16 DIP, próbki palety 22 DIP, ostatnie kolory 16 DIP, kółka kolorów 22/16 DIP, a pole zoomu 24 DIP. Wszystkie kontrolki mieszczą się i są wyśrodkowane w 36 DIP pasku.
- `Project.md` opisuje nowe szerokości pasków, skalę ikon 16 DIP, belkę stopki 36 DIP oraz mniejsze cele dotykowe (30 DIP) w kompaktowych paskach slim jako świadome odstępstwo do weryfikacji dotyku na Surface Go 2.
- Build 261230008: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`; odświeżone zrzuty headless (w tym kompakt, slim, różdżka i pełna paleta w stopce) oraz dokumentacja.

## Paski slim 48 DIP — korekta po próbie 36 DIP (30.12.2026, Beta · Build 261230010)

- Paski slim w trybie kompaktowym mają teraz **48 DIP szerokości** (1 DIP obramowania + 5 DIP paddingu + 36 DIP treści) — kompromis między poprzednimi 58 DIP a zbyt wąskimi 36 DIP. Obie karty (lewa i prawa) mają tę samą szerokość i ten sam padding.
- Lewy pasek: wewnętrzna kolumna 36 DIP, przyciski narzędzi i akcji obrazu **36 × 36 DIP** (aktywny kafel 34 × 34 DIP z wcięciem). Prawy pasek: przyciski i przełączniki **36 × 36 DIP**, pionowe suwaki **32 DIP** szerokości. Ikony pozostały w skali **16 DIP**, a stopka i belka tytułu nadal mają **36 DIP**.
- Zaktualizowano testy UI (szerokości 48/36, padding 5, przyciski 36 × 36, suwak 32, kafel 34) oraz `Project.md`, `README*`, `docs/SCREENSHOTS.md` i zrzuty headless.
- Build 261230010: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`; odświeżone zrzuty (m.in. `main-slim`, `main-compact-slim`, `slim-wand`).

## Siatka kształtów tylko z ikonami (30.12.2026, Beta · Build 261230012)

- Z okna wyboru kształtu (przytrzymanie narzędzia Figury) usunięto podpisy nazw pod ikonami. Kafelki są teraz kwadratowe **46 × 46 DIP** z ikoną **22 DIP**; nagłówek „Figura” i licznik kształtów zostały, a nazwa każdego kształtu jest nadal dostępna w tooltipie i nazwie dostępności (`AutomationProperties.Name`).
- Zaktualizowano testy UI (17 ikonowych kafelków, brak widocznych podpisów, tooltipy i nazwy dostępności, kwadrat 46 DIP z glifem 22 DIP), `Project.md`, `docs/SCREENSHOTS.md` oraz zrzuty `shapes-flyout.png` i `slim-shapes-flyout.png`.
- Build 261230012: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`; odświeżone zrzuty headless.

## Nazwa dokumentu w belce tytułu i dopasowanie obrazu w stopce (30.12.2026, Beta · Build 261230015)

- Nazwa dokumentu przeniesiona do belki tytułu: `Paintly · Bez tytułu` (po marce cienka kropka separatora i nazwa pliku). Niezapisane zmiany pokazuje osobna akcentowa kropka po nazwie, widoczna tylko przy `IsDirty`; długie nazwy są skracane wielokropkiem, a pełna nazwa jest w tooltipie.
- Tytuł nowego dokumentu to `Bez tytułu` (EN: `Untitled`) i zmienia się na nazwę pliku po pierwszym udanym zapisie albo od razu po otwarciu istniejącego pliku. Anulowany lub nieudany zapis nie zmienia tytułu; `Zapisz jako` ustawia nową nazwę po zapisie. `DocumentName` jest oddzielone od `DocumentTitle` (z markerem `•`), z powiadomieniami dla obu właściwości.
- Usunięto cały górny pasek nad płótnem (tytuł + przycisk „Cały obraz”); canvas zyskuje ok. 50 DIP wysokości. Przycisk dopasowania jest teraz ikoną 16 DIP w przycisku 32 × 32 DIP w prawej części stopki, obok zoomu, z tym samym tooltipem i `Ctrl+0`.
- Testy: sprawdzane miejsce nazwy w belce, ukryta/widoczna kropka zmian, przejścia `Bez tytułu` → nazwa pliku po zapisie (w tym znacznik `•` przed zapisem), obecność i rozmiar przycisku „Cały obraz” w stopce. Zaktualizowano `Project.md`, README, dokumentację i zrzuty headless.
- Build 261230015: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`.

