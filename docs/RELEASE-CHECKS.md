# Paintly — Beta, kontrole wydania

> **Aktualizacja 24.12.2026:** obowiązują Build ID `YYMMDDNNN` i `build-state.json` (`Release.md`). Bieżąca lokalna kopia testowa: `artifacts/Paintly-Beta-261224055/`; poniższy opis 0.2.0-beta.1 jest historyczny, pakiety milowe trafiają do `Releases/Paintly-Beta-<BuildID>/` po zgodzie właściciela.


## Aktualna paczka — 0.2.0-beta.1 (05.12.2026)

Paczka rozwojowa znajduje się w `Releases/Paintly-0.2.0-beta.1/` (46 plików, ok. 28 MB). Zgodnie z `Structure.md` i `Release.md`:

- brak `App/`, brak ZIP-a;
- `Paintly.exe`, `Paintly.dll`, `Paintly.deps.json`, `Paintly.runtimeconfig.json`, biblioteki zarządzane i natywne w katalogu głównym paczki;
- `assets/icons/paintly.ico` i `assets/images/logo.png` w podfolderze `assets/`;
- `START.txt`, `THIRD-PARTY-NOTICES.txt` i `licenses/` obok aplikacji;
- `Paintly.lnk` w katalogu paczki, wskazujący `Paintly.exe`, z katalogiem roboczym paczki i ikoną EXE;
- brak `lib/`, `lang/` i `config/`: .NET ładuje biblioteki z katalogu aplikacji, a zasoby językowe i konfiguracja nie są jeszcze zewnętrzne.

Publikacja: Release, `win-x64`, framework dependent. `Paintly.runtimeconfig.json` wskazuje `Microsoft.NETCore.App` 10.0.0; w paczce nie ma `coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll` ani `System.Private.CoreLib.dll`. Wymagany jest .NET Runtime 10.0 x64 (minimum 10.0.0 lub zgodna aktualizacja 10.0.x). EXE sprawdzono jako PE x64.

Kompilacja Release: 0 błędów i 0 ostrzeżeń. Pełny `tests/Paintly.Tests`, w tym izolowany proces UI, przeszedł. Zrzuty headless są identyczne z poprzednimi, co potwierdza poprawne ładowanie logo i ikony z `assets/`.

Zakres 0.2.0-beta.1: przebudowa repozytorium i paczki do standardu, przeniesienie assetów do `assets/`, skryptów do `tools/`, testów do `tests/Paintly.Tests`, nowy płaski układ paczki i normalizacja wersji/fazy. Funkcjonalność aplikacji nie została zmieniona.

## Historyczne paczki

### 0.1.2-beta.1 — 23.11.2026

Paczka ZIP z folderem `App/` i skrótem obok. Została zarchiwizowana poza projektem 05.12.2026 podczas przejścia na nowy standard. Zawierała 45 plików, instrukcję, notices i licencje; wymagała .NET Runtime 10.0 x64.

### 0.1.1 — 08.11.2026

Historyczny folder `Releases/Pixicon-0.1.1` (nazwa folderu wskazana wcześniej przez właściciela), zarchiwizowany poza projektem. Wszystkie pliki aplikacji, instrukcja i licencje były w `App/`; obok znajdował się `Paintly.lnk` wskazujący `App/Paintly.exe`.

## Pomiary FHD i 4K

Jednorazowa próba diagnostyczna na komputerze roboczym, .NET 10, Release. Test wiadra zmienia cały jednolity obraz; czas obejmuje kopie rastrów i instalację historii. Wyniki zależą od procesora, obciążenia i dysku; nie są pomiarem Surface Go ani gwarancją opóźnienia interfejsu.

| Operacja | 1920×1080 przed | 1920×1080 po | 3840×2160 przed | 3840×2160 po |
|---|---:|---:|---:|---:|
| Wiadro: całe płótno | 1835 ms | 68 ms | 6443 ms | 174 ms |
| Pędzel i zatwierdzenie | 18 ms | 19 ms | 46 ms | 50 ms |
| Cofnij + Ponów | 3 ms | 4 ms | 15 ms | 17 ms |
| Zapis PNG | 61 ms | 60 ms | 222 ms | 227 ms |
| Otwórz PNG i skan alfa | 40 ms | 38 ms | 123 ms | 107 ms |
| Skalowanie do 75% | 8 ms | 7 ms | 26 ms | 29 ms |
| Obrót 180° | 3 ms | 4 ms | 12 ms | 13 ms |

Historia zachowuje limit 128 MiB i 100 wpisów, sprawdzany w regresjach i pomiarze. W scenariuszu 4K zajmowała około 81 MiB. Prywatna pamięć procesu po operacjach wynosiła około 293 MiB; obejmuje środowisko .NET, migawki, kod i pamięć podręczną, nie jest pomiarem wyłącznie dokumentu.

Odtworzenie pomiaru: `dotnet run --project tests/Paintly.Tests -c Release -- --performance`. Raport JSON trafia do ignorowanego `tests/artifacts`.

## Kontrola funkcji i układu

- Kompilacja Release i pełny zestaw testów: przechodzą. Zakres obejmuje etapy 2–5 oraz regresje kompozycji, nietypowych formatów, paddingu, HEX, dopasowania, szybkich kresek i wyboru koloru.
- Testy kontrolek działają w osobnym procesie Avalonia.Headless, aby zapewnić stały wątek UI.
- Symulowane skalowania 100/125/150/200%, układ pionowy i poziomy oraz oba motywy: przechodzą. Nie jest to fizyczna macierz monitorów Windows ani test digitizera.
- Wcześniejsza kontrola zwykłego okna Windows objęła uruchomienie, rysowanie, cofnięcie, Cały obraz, zmianę motywu, wpisanie `#C14B52` i ikony transformacji. Po przebudowie paczki wymagane jest ponowne uruchomienie na Windows.
- Brak instalatora, podpisu cyfrowego i automatycznej aktualizacji. Ustawienia nie są utrwalane.
- Nacisk, dotyk, położenie dłoni i odwracanie rysika wymagają próby sprzętowej: [SURFACE-TESTS.md](SURFACE-TESTS.md).

## Otwarte punkty przed RC

1. Uruchomienie nowej paczki na Windows 11 i kontrola ikony EXE, logo w nagłówku, dialogów oraz skrótu.
2. Trwałe ustawienia, lokalizacja PL/EN, motyw System i About.
3. Próby sprzętowe Surface Go 2.
4. Wybór zakresu RC/RTM i formatów instalatorów przez właściciela.
