# Stan projektu Paintly

Aktualizacja z 05.12.2026.

## Obecny stan

Projekt jest w fazie **Beta**. Aktualny lokalny **Build ID: 261224079** (`Beta · Build 261224079`); wersja `0.x` nie jest już używana przed RTM.

Etapy 1–6 są ukończone i opisane w [PLAN.md](PLAN.md). Repozytorium zostało przekształcone według standardu z `Projects/Agents Standard Developement Workflow`:

- dokumenty standardu w katalogu głównym: `AGENTS.md`, `Project.md`, `Release.md`, `Structure.md`, `Github.md`, `Design.md`, `START-PROJECT.prompt.md`;
- assety w `assets/` (`icons/paintly.ico`, `images/logo.png`, `icon.png` dla OpenCode);
- skrypty i materiały pakowania w `tools/`;
- testy w `tests/Paintly.Tests` zamiast `tests/Paintly.Checks`;
- lokalne kopie testowe jako foldery `artifacts/Paintly-Beta-<BuildID>/` bez `App/` i bez ZIP-a (zachowywane 3 najnowsze); pakiety milowe dopiero w `Releases/Paintly-Beta-<BuildID>/` po zgodzie;
- EXE, biblioteki i pliki runtime w katalogu głównym paczki, branding w `assets/`, instrukcja, notices i licencje obok;
- skrót `Paintly.lnk` w folderze paczki, wskazujący `Paintly.exe`.

Szczegóły układu i świadomych odstępstw: [Project.md](../Project.md) §5.6 i §15.

## Weryfikacja transformacji

- `dotnet build Paintly.sln -c Release` — 0 błędów, 0 ostrzeżeń.
- `dotnet run --project tests/Paintly.Tests -c Release` — wszystkie testy, w tym izolowany proces UI, przeszły.
- Zrzuty headless są identyczne z poprzednimi; logo i ikona ładowane z `assets/` działają.
- Paczka `artifacts/Paintly-Beta-261224079/` sprawdzona pod kątem EXE x64, braku `App/`, zależności od systemowego .NET Runtime i obecności `assets/`; skrót `.lnk` jest tworzony przez skrypt na Windows.
- Fizyczne zachowanie rysika, dotyku i odrzucania dłoni nadal wymaga próby na Surface Go 2 według [SURFACE-TESTS.md](SURFACE-TESTS.md). Nie deklarujemy jej wyniku.

## Otwarte luki względem standardu

Zaplanowane na następny etap (Beta — zgodność ze standardem):

1. Trwałe ustawienia aplikacji.
2. Lokalizacja PL/EN.
3. Motyw Light/Dark/System z zapisem wyboru.
4. Okno About/O programie z wersją i buildem.
5. Placeholdery linków twórcy/wsparcia, jeśli właściciel je zatwierdzi.

Świadome odstępstwa projektowe: większe okno i pasek tytułu, ciemny motyw domyślny do czasu wdrożenia wyboru motywu, pojedynczy projekt testowy z izolowanym UI.

## Następny etap

1. Ocena transformacji przez właściciela.
2. Po akceptacji: commit i push zgodnie z [Github.md](../Github.md).
3. Etap zgodności: ustawienia, lokalizacja, motywy i About.
4. Próby sprzętowe na Surface Go 2.
5. Decyzja o zakresie RC/RTM i ewentualnych instalatorach.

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

- Wprowadzono Build ID `YYMMDDNNN` i `build-state.json`; `tools/Build.ps1` alokuje ID przed kompilacją, buduje z `/p:BuildId` i `/p:Phase` oraz aktualizuje lokalną kopię w `artifacts/Paintly-Beta-<BuildID>/`. Pierwsze nieudane kompilacje zużyły ID 261224001–261224003; pierwszy poprawny build to 261224004, finalny 261224079.
- About pokazuje `Beta` i `Build <BuildID>`.
- Kursor w stylu GIMP: ukryty kursor systemowy nad płótnem, własny wskaźnik rysowany wektorowo (okrąg grubości narzędzia + kropka środka dla narzędzi pędzlowych, krzyżyk + kropka dla pozostałych, mała ikona narzędzia w prawym dolnym rogu; uwzględnia zoom, rozmiar i limit Ołówka 8 px).
- Narzędzie Tekst: kliknięcie płótna tworzy edytowalne pole tekstowe i od razu włącza pisanie na płótnie (natywny edytor z kursorem, zaznaczaniem i polskimi znakami). Pole ma ramkę z 4 uchwytami, zawija tekst do szerokości i rośnie w wysokości; kliknięcie poza polem lub zmiana narzędzia zatwierdza tekst (puste pole jest usuwane), a ramka znika. Zapis/eksport oraz operacje obrazu (obrót, odbicie, zmiana rozmiaru, kadrowanie) wypalają tekst do bitmapy; Undo/Redo przywraca edytowalne pole.
- Nowe narzędzie Kursor (skrót V): nic nie rysuje. Kliknięcie istniejącego pola tekstowego wznawia edycję, przeciągnięcie za ramkę przesuwa pole, uchwyty zmieniają rozmiar, Delete/Backspace usuwa zaznaczone pole, Escape kończy edycję, kliknięcie poza odznacza. Prawy panel pokazuje ustawienia tekstu (czcionka, rozmiar, B/I, krycie, kolor), działające na żywo na aktywnym polu; gdy żadne pole nie jest aktywne, ustawiają wartości dla nowego pola.
- Kursor nad narzędziami Tekst i Kursor nie ma krzyżyka ani ikony narzędzia — widoczny jest tylko edytor/pole tekstowe z ramką i uchwytami. W trybie tekstu pojedynczy palec tworzy/edytuje pole (nie przesuwa płótna), a dwa palce nadal przesuwają i skalują widok.
- Edytor tekstu: migający kursor ma kolor tekstu (pełne krycie), więc nie jest biały na jasnym płótnie i nie zasłania ostatniej litery. Narożniki ramki pokazują ukośne kursory zmiany rozmiaru (`↖↘` / `↗↙`), a krawędzie — czterokierunkowy kursor przesuwania.
- Dodano: kolory specjalne (złoty z brokatem, tęcza/gradient), paletę 48 kolorów, okrągłe kafelki szybkiej palety, opcję kanału Alpha w przesuwaniu, okrągłe ikony kursora zgodne z paskiem, popup ustawień pod zębatką, niższe belki, ikonowe przyciski plików, listę akcji obrazu w sidebarze, wyśrodkowany nagłówek „Narzędzia”.

- Ikony paska plików (Nowy, Otwórz, Zapisz, Cofnij, Ponów) przerysowane w jednym układzie 24×24 i centrowane w przyciskach. Otwórz to teraz klasyczny otwarty folder z wyraźnym uchem i uchyloną przednią klapką, tej samej wysokości co Nowy/Zapisz (20 px) i na wspólnej linii pionowej pośrodku belki tytułu.
- Prawy pasek ustawień ma wariant slim (44 px) w trybie kompaktowym, analogiczny do lewego paska ikon. Pokazuje pionowe suwaki z ikoną i wartością (Rozmiar, Krycie, Stabilizacja, Tolerancja, rozmiar czcionki), przełączniki (wypełnienie, B/I, lasso, kanał Alpha) oraz przycisk pomocy z opisem narzędzia. Figury otwierają dotychczasową siatkę kształtów w flyoucie po lewej, a Tekst/Kursor — flyout czcionki (`Aa`) z dokładnym rozmiarem. Suwaki obsługują mysz, rysik, dotyk, kółko i klawiaturę. Prawy slim jest domyślnie widoczny w trybie kompaktowym i wyłączany przyciskiem w stopce; wtedy parametry otwiera awaryjny popup. Pełny panel w trybie Pełnym bez zmian.
- Slim prawy pasek dopracowany po uwagach: własny pionowy suwak (`SlimSlider`) rysuje tor, wypełnienie i uchwyt dokładnie na osi kontrolki, więc ikona, podpis, wartość i pasek są w jednej linii. Zwiększono odstępy między ikoną a paskiem i między grupami, dodano krótkie podpisy pod każdą kontrolką oraz czytelniejsze ikony (średnica, kropla, fala stabilizacji, przenikające się koła tolerancji, lasso, kadr, alpha, reset). Karta slim ma wysokość treści (nie pełnej wysokości) z ograniczeniem do dostępnego miejsca i przewijaniem tylko w razie potrzeby. W lewym pasku ostatnie pięć akcji obrazu (rozmiar, obroty, odbicia) ma ikony w jednej kolumnie z resztą narzędzi — także w wersji pełnej i slim.
