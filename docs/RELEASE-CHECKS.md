# Paintly — Release Candidate Windows

## Aktualna paczka — 23.11.2026

Paintly 0.1.2 to lokalna paczka testowa pierwszej aktualizacji. Folder `Releases/Paintly-0.1.2` zawiera `App` z 45 plikami (w tym `START.txt`, notices i licencje) oraz `Paintly.lnk` bezpośrednio obok. Skrót wskazuje `App/Paintly.exe`, używa jego ikony i ma katalog roboczy `App`; cel, katalog i ikonę odczytano ponownie po utworzeniu. Obok `App` nie ma innych plików.

Publikacja Release, win-x64, framework dependent, bez ZIP i bez dołączonego .NET. `Paintly.runtimeconfig.json` wskazuje `Microsoft.NETCore.App` 10.0.0; w `App` nie ma `coreclr.dll`, `hostfxr.dll` ani `hostpolicy.dll`. Wymagany jest .NET Runtime 10.0 x64 (minimum 10.0.0 lub zgodna aktualizacja 10.0.x). EXE sprawdzono jako PE x64.

Kompilacja Release zakończyła się bez błędów i ostrzeżeń. Pełny zestaw Paintly.Checks, w tym izolowany proces UI oraz nowe `StrokeLatencyChecks` i `ColorPickerChecks`, przeszedł. Po pakowaniu usunięto bin/obj, `tests/artifacts` i core dumpy; obie paczki (`Paintly-0.1.2` i `Pixicon-0.1.1`) zachowano zgodnie z decyzją użytkownika. Paczki są ignorowane przez Git.

Zakres 0.1.2: ograniczenie opóźnienia śladu rysika, odświeżenie interfejsu oraz paleta 24 kolorów z wizualnym wyborem koloru. Po pierwszych testach paczkę odświeżono: picker koloru na końcu palety, panel pędzli 3×3 z półprzezroczystym tłem, własny pasek zoomu bez ucięcia oraz menu z ikonami i skrótami. Zrzuty ekranu: [SCREENSHOTS.md](SCREENSHOTS.md). Fizyczne opóźnienie, nacisk, gesty i palm rejection pozostają do potwierdzenia na Surface; nie deklarujemy ich wyniku. Procedura: [SURFACE-TESTS.md](SURFACE-TESTS.md).

## Paczka 0.1.1 — 08.11.2026

Paintly 0.1.1 ma status Release Candidate. Paczka jest zwykłym folderem `Releases/Pixicon-0.1.1`, zgodnie z nazwą folderu wskazaną przez użytkownika. Wszystkie pliki aplikacji, instrukcja i licencje są w `App`; obok znajduje się wyłącznie `Paintly.lnk`, wskazujący na `App/Paintly.exe` i korzystający z jego ikony. Nazwa aplikacji w projekcie pozostaje Paintly.

Publikacja Release, win-x64, framework dependent, bez ZIP i bez dołączonego .NET. Wymagany jest .NET Runtime 10.0 x64 (`Microsoft.NETCore.App`, minimum 10.0.0 lub zgodna aktualizacja 10.0.x), odczytany z runtimeconfig. Skrypt `scripts/Publish-Windows.ps1 -PackageName Pixicon` odtwarza ten układ, odczytuje metadane projektu i sprawdza architekturę PE, brak plików własnego runtime oraz skrót po ponownym odczycie.

Kompilacja Release zakończyła się bez błędów i ostrzeżeń. Pełny zestaw Paintly.Checks, w tym izolowany proces UI i regresja kolejnych szybkich kresek rysika, przeszedł. Paczka jest ignorowana przez Git; zapis Release Candidate w repozytorium dotyczy źródeł, dokumentacji, profilu i skryptu publikowania.

Po końcowym porządkowaniu ponownie potwierdzono istnienie EXE i skrótu, jego cel, katalog roboczy oraz ikonę, architekturę x64 i zależność od systemowego runtime. App zawiera 45 plików wraz z instrukcją i licencjami; folder wersji zawiera tylko App i Paintly.lnk. Foldery bin/obj obu projektów, poprzednią paczkę Paintly-0.1.1 oraz lokalne pliki pomocnicze z artifacts przeniesiono do Kosza po sprawdzeniu ścieżek i braku plików śledzonych przez Git. Oczyszczony katalog wymaga ponownej kompilacji przed uruchamianiem testów ze źródeł.

## Historia pierwszej paczki i pomiarów

Wersja 0.1.1 z 04.11.2026 poprawiła obsługę szybkich kresek rysikiem oraz ukryła jego aplikacyjną ikonę i obrys rozmiaru. Poniższe pomiary i kontrola pierwszej paczki dotyczą historycznej wersji 0.1.0. Wcześniejszy ZIP z własnym .NET zastąpiono opisanym wyżej folderem framework dependent.

Data pierwszych pomiarów: 02.11.2026. Zaakceptowany etap 5 zapisano na GitHub w commicie 28852af przed rozpoczęciem prac. Opis ZIP i własnego runtime w sekcjach historycznych poniżej dotyczy tamtej paczki.

## Zakres zmian

- Wiadro używa dostępu do pamięci pikseli przez Span zamiast wywoływać GetPixel/SetPixel dla każdego punktu. Zachowuje granice, zaznaczenia, domykanie krawędzi antyaliasingu i kompozycję na przezroczystości. Kod uwzględnia kolejność BGRA/RGBA, premultiplikację i rzeczywisty krok wiersza; rzadsze formaty są konwertowane raz. Bez unsafe i nowych zależności produkcyjnych.
- Skan alfa po imporcie i zapis 24-bit BMP korzystają z pamięci wierszy. Kodowanie PNG/WebP/JPEG nadal wykonują dostępne kodeki Skia. Atomowy zapis i historia pozostają bez zmian.
- Ujednolicone kolory kontrolek w obu motywach, spokojniejszy pasek poleceń, niższe suwaki, wspólny komponent ikon i etykiet, ikony transformacji i akcji okien. Kompaktowe narzędzia nadal mają 44×44 DIP, stopka 48 DIP. Usunięto techniczne oznaczenie etapu z płótna.
- Cały obraz / Ctrl+0 dopasowuje widok bez zmiany pikseli. Własny kolor HEX ma walidację zachowującą poprzedni prawidłowy kolor podczas edycji.
- Profil WindowsPortable i skrypt Publish-Windows.ps1 tworzą lokalny folder z własnym .NET, ZIP, SHA-256 i manifest źródła. Dołączono instrukcję oraz teksty licencji i notices zależności, w tym bieżącej wersji runtime.

## Pomiary FHD i 4K

Jedna diagnostyczna próba na tym komputerze po małym rozgrzaniu kodu, .NET 10.0.13, Release. Test wiadra zmienia cały jednolity obraz. Czas zawiera kopie rastrów i instalację historii. Pozostałe operacje mierzone na rzeczywistych plikach PNG. Wyniki zależą od procesora, obciążenia i dysku; nie są pomiarami Surface Go ani gwarancją opóźnienia interfejsu.

| Operacja | 1920×1080 przed | 1920×1080 po | 3840×2160 przed | 3840×2160 po |
|---|---:|---:|---:|---:|
| Wiadro: całe płótno | 1835 ms | 68 ms | 6443 ms | 174 ms |
| Pędzel i zatwierdzenie | 18 ms | 19 ms | 46 ms | 50 ms |
| Cofnij + Ponów | 3 ms | 4 ms | 15 ms | 17 ms |
| Zapis PNG | 61 ms | 60 ms | 222 ms | 227 ms |
| Otwórz PNG i skan alfa | 40 ms | 38 ms | 123 ms | 107 ms |
| Skalowanie do 75% | 8 ms | 7 ms | 26 ms | 29 ms |
| Obrót 180° | 3 ms | 4 ms | 12 ms | 13 ms |

To około 27× szybsze wiadro w FHD i 37× w 4K w tej konkretnej próbie. Inne małe różnice mieszczą się w zmienności takiego pojedynczego pomiaru; nie przypisujemy im znaczenia.

Historia zachowuje limit 128 MiB i 100 wpisów, sprawdzany w regresjach oraz w pomiarze. W scenariuszu 4K zajmowała około 81 MiB. Prywatna pamięć całego procesu w jednym punkcie po operacjach wynosiła około 293 MiB; obejmuje środowisko .NET, migawki, kod i pamięć podręczną, nie jest pomiarem wyłącznie dokumentu ani dowodem braku wycieków. Sprawdzono anulowanie wszystkich rodzajów podglądu, cofanie/ponawianie, zwalnianie historii i idempotentne zamknięcie dokumentu.

Odtworzenie pomiaru: `dotnet run --project tests/Paintly.Checks -c Release -- --performance`. Raport JSON trafia do tests/artifacts. Pierwotny raport bazowy jest lokalnym artefaktem z wersji sprzed optymalizacji; nie nadpisuj go parametrem --baseline po zmianie algorytmu, jeśli ma służyć jako punkt porównania.

## Kontrola funkcji i układu

- Kompilacja Release i pełny Paintly.Checks: przechodzą. Zakres obejmuje etapy 2–5 oraz nowe regresje kompozycji, nietypowych formatów, paddingu, HEX i dopasowania.
- Testy kontrolek pracują w osobnym procesie Avalonia.Headless, aby zapewnić stały wątek UI mimo asynchronicznej części konsolowej.
- Symulowane skalowania 100%, 125%, 150% i 200%, układ pionowy i poziomy, oba motywy: przechodzą. Nie jest to fizyczna macierz monitorów Windows ani test digitizera.
- W zwykłym oknie rozpakowanej paczki: uruchomienie, rysowanie, pojedyncze cofnięcie, Cały obraz, zmiana motywu, wpisanie #C14B52 i kontrola ikon transformacji: sprawdzono.
- Proces z rozpakowanej paczki ładował hostfxr.dll, coreclr.dll i libSkiaSharp.dll z własnego katalogu. Runtimeconfig zawiera includedFrameworks Microsoft.NETCore.App 10.0.13; paczka nie odwołuje się do systemowego .NET jako wymaganego frameworka. Nie przeprowadzono osobnej próby na świeżym systemie bez zainstalowanego SDK.

## Historyczne artefakty etapu 6

Pierwsza paczka powstała jako artifacts/releases/Paintly-0.1.0-win-x64.zip, plik .sha256 oraz manifest .json. Wersja Intel/AMD Windows x64, folder z plikami, bez przycinania i pojedynczego EXE. Te historyczne wyniki zostały usunięte podczas porządkowania; aktualna lokalizacja i wymagany runtime są podane na początku dokumentu.

Nie ma instalatora, podpisu cyfrowego ani automatycznej aktualizacji. Ustawienia nie są utrwalane. Nacisk, dotyk, położenie dłoni i odwracanie konkretnego rysika wymagają nadal próby sprzętowej odłożonej przez użytkownika: SURFACE-TESTS.md. Te punkty pozostają otwarte do końcowego sprawdzenia i nie mają zadeklarowanego wyniku.

Źródła przygotowania profilu i stylów: [publikowanie aplikacji .NET](https://learn.microsoft.com/en-us/dotnet/core/deploying/), [selektory stylów Avalonia](https://docs.avaloniaui.net/docs/styling/style-selectors), [style i stany przycisków](https://docs.avaloniaui.net/troubleshooting/ui-development/styles). API pikseli zweryfikowano w lokalnym SkiaSharp 3.119.4 i testach rastra.
