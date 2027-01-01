# Paintly — RC, kontrole wydania

> **Aktualizacja 01.01.2027:** obowiązują Build ID `YYMMDDNNN` i `build-state.json` (`Release.md`). Aktualny kandydat RC to **Build 270101015**; finalna paczka: `Releases/Paintly-RC-270101015/` (foldery + ZIP), opublikowana jako GitHub Release **`rc-270101015`** w publicznym repozytorium `bartku-eu/Paintly`. Poprzedni Release `rc-261230034` pozostaje dostępny. Poniższe opisy 0.2.0-beta.1 i 0.1.x są historyczne.

## Aktualna paczka RC — Build 270101015 (01.01.2027)

Przygotowano oba warianty Windows x64 w `Releases/Paintly-RC-270101015/` oraz ZIP-y o nazwach opisujących tryb publikacji:

```text
Releases/Paintly-RC-270101015/
├── windows-x64-fd/   framework-dependent, 45 plików, 27,9 MB
├── windows-x64-sc/   self-contained, 232 pliki, 104,6 MB
├── Paintly-RC-270101015-windows-x64-framework-dependent-requires-dotnet-10.zip   11,1 MiB
└── Paintly-RC-270101015-windows-x64-self-contained-includes-dotnet-10.zip        45,0 MiB
```

- **framework-dependent (fd):** `Paintly.exe` (PE x64), `Paintly.dll`, `.deps.json`, `.runtimeconfig.json`, biblioteki zarządzane i natywne, `assets/icons/paintly.ico`, `assets/images/logo.png`, `START.txt`, `THIRD-PARTY-NOTICES.txt`, `licenses/`; `Paintly.runtimeconfig.json` wskazuje `Microsoft.NETCore.App` **10.0.0**; brak `coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll`, `System.Private.CoreLib.dll`; wymaga .NET Runtime 10.0 x64.
- **self-contained (sc):** te same zasoby i pliki aplikacji oraz komplet runtime .NET 10 (`coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll`, `System.Private.CoreLib.dll`, `clrjit.dll`, `includedFrameworks` **10.0.15**); nie wymaga instalowania .NET.
- Oba warianty: brak `App/`, brak `.pdb`, brak `Paintly.lnk` (paczki zbudowane na Linux; skrót opisany w `START.txt`); `START.txt` ma `RC Build 270101015` i właściwy tryb publikacji.
- ZIP-y mają folder najwyższego poziomu z nazwą wariantu; 45 / 232 pliki, bez `.pdb` i `App/`. SHA-256:
  - fd: `d1bf3869249e5fbe390459eaac5418ea24432a53819624792161d6b02cc406fd`
  - sc: `e398ca9b9e15a4f56d48d51c3533e3f8a05b5c7a15f9c8a25c7b1b077d291d0d`

### Weryfikacja i publikacja

- `pwsh -NoProfile -File tools/Publish-RC.ps1`: kompilacja Release **0 błędów, 0 ostrzeżeń**; `ALL CHECKS PASSED`, `UI CHECKS PASSED`; skrypt sprawdził strukturę, PE x64, runtime obu wariantów oraz brak `App/` i `.pdb`.
- Zrzuty headless Build 270101015: `docs/screenshots/about.png`, `about-dark.png`, `about-narrow.png`, `slim-wand.png`.
- **GitHub Release `rc-270101015`** (pre-release, RC): załączone oba ZIP-y; repozytorium `bartku-eu/Paintly` publiczne. Poprzedni `rc-261230034` pozostał w Releases.
- W `artifacts/` pozostają testowe paczki `270101015`, `270101014` i `270101013` (aktualna plus dwie poprzednie). W `Releases/` pozostają `270101015` i `261230034`.
- **Weryfikacja fizycznego Windows:** właściciel testował iteracje diagnostyczne na Surface Go 2; końcowe potwierdzenie paczki `270101015` na Windows 11 / Surface Go 2 jest nadal wymagane.

## Historyczna paczka w Releases — Build 261230026 (30.12.2026, nietknięta bez zgody)

Zgodnie z `Release.md` §8.2 i `profiles/avalonia.md` przygotowano oba warianty Windows x64 w jednym folderze milowym:

```text
Releases/Paintly-RC-261230026/
├── windows-x64-fd/   framework-dependent, 45 plików, 27,9 MB
└── windows-x64-sc/   self-contained, 232 pliki, 104,6 MB
```

### windows-x64-fd — framework-dependent

- `Paintly.exe` (PE x64), `Paintly.dll`, `Paintly.deps.json`, `Paintly.runtimeconfig.json`, biblioteki zarządzane i natywne (w tym `SkiaSharp.dll`, `libSkiaSharp.dll`, `av_libglesv2.dll`) w katalogu głównym paczki.
- `Paintly.runtimeconfig.json` wskazuje `Microsoft.NETCore.App` **10.0.0**; brak `coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll` i `System.Private.CoreLib.dll`.
- Wymaga zainstalowanego **.NET Runtime 10.0 x64** (`Microsoft.NETCore.App` 10.0.0 lub zgodna aktualizacja 10.0.x). SDK nie jest potrzebny.
- Zawiera `assets/icons/paintly.ico`, `assets/images/logo.png`, `START.txt`, `THIRD-PARTY-NOTICES.txt` i `licenses/`.

### windows-x64-sc — self-contained

- `Paintly.exe` (PE x64), `Paintly.dll`, `.deps.json`, `.runtimeconfig.json` oraz komplet wymaganego środowiska .NET 10 w katalogu paczki (`coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll`, `System.Private.CoreLib.dll`, `clrjit.dll` i pozostałe pliki runtime).
- `Paintly.runtimeconfig.json` ma `includedFrameworks` z `Microsoft.NETCore.App` **10.0.15**; nie wymaga instalowania .NET Runtime ani SDK na komputerze docelowym.
- Zawiera te same zasoby, instrukcję, notices i licencje co wariant framework-dependent.

### Wspólne sprawdzenia paczek

- Brak `App/`, brak plików `.pdb`; brak `Paintly.lnk`, ponieważ paczki zostały zbudowane na Linux (skrót jest tworzony tylko na hoście Windows i jest opisany w `START.txt`).
- `START.txt` w każdej paczce ma właściwą wersję `RC Build 261230026`, tryb publikacji (`framework-dependent` / `self-contained`) i wymagania środowiska; brak nierozwiniętych placeholderów.
- Paczki są folderami, nie ZIP-ami; nie są podpisane cyfrowo i nie mają instalatora ani auto-update.

### Weryfikacja

- `pwsh -NoProfile -File tools/Publish-RC.ps1`: kompilacja Release **0 błędów, 0 ostrzeżeń**; pełny zestaw testów i izolowany UI: `ALL CHECKS PASSED`, `UI CHECKS PASSED`.
- Skrypt sprawdził strukturę, architekturę PE x64, wymagania runtime dla obu wariantów oraz brak `App/` i `.pdb`.
- Odświeżono i obejrzano zrzuty headless w `docs/screenshots/`; `about.png` i `about-dark.png` pokazują dwupanelowy panel „O programie” z `RC`, `Build 261230026`, osobnymi polami Wersja/Build, twórcą BARTKU.EU, aktywnymi linkami strony/GitHub i nieaktywnymi slotami Facebook/X „wkrótce”; zamykanie odbywa się tylko przez X w belce tytułu (bez dodatkowego przycisku w stopce). `about-narrow.png` pokazuje układ pionowy poniżej 560 DIP.
- **Nie zweryfikowano na fizycznym Windows:** uruchomienia `Paintly.exe`, natywnej ramki okna, skalowania DPI, rysika, dotyku i odrywania dłoni. Wymaga próby właściciela na Windows 11 / Surface Go 2.

## Historyczna paczka — 0.2.0-beta.1 (05.12.2026)

Paczka rozwojowa znajdowała się w `Releases/Paintly-0.2.0-beta.1/` (46 plików, ok. 28 MB). Zgodnie z `Structure.md` i `Release.md`:

- brak `App/`, brak ZIP-a;
- `Paintly.exe`, `Paintly.dll`, `Paintly.deps.json`, `Paintly.runtimeconfig.json`, biblioteki zarządzane i natywne w katalogu głównym paczki;
- `assets/icons/paintly.ico` i `assets/images/logo.png` w podfolderze `assets/`;
- `START.txt`, `THIRD-PARTY-NOTICES.txt` i `licenses/` obok aplikacji;
- `Paintly.lnk` w katalogu paczki, wskazujący `Paintly.exe`, z katalogiem roboczym paczki i ikoną EXE;
- brak `lib/`, `lang/` i `config/`: .NET ładuje biblioteki z katalogu aplikacji, a zasoby językowe i konfiguracja nie są jeszcze zewnętrzne.

Publikacja: Release, `win-x64`, framework dependent. `Paintly.runtimeconfig.json` wskazywał `Microsoft.NETCore.App` 10.0.0; w paczce nie było `coreclr.dll`, `hostfxr.dll`, `hostpolicy.dll` ani `System.Private.CoreLib.dll`. Wymagany był .NET Runtime 10.0 x64. EXE sprawdzono jako PE x64.

Zakres 0.2.0-beta.1: przebudowa repozytorium i paczki do standardu, przeniesienie assetów do `assets/`, skryptów do `tools/`, testów do `tests/Paintly.Tests`, nowy płaski układ paczki i normalizacja wersji/fazy. Funkcjonalność aplikacji nie została wtedy zmieniona.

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

Historia zachowuje limit 128 MiB i 100 wpisów, sprawdzany w regresjach i pomiarze. W scenariuszu 4K zajmowała około 81 MiB. Prywatna pamięć procesu po operacjach wynosiła około 293 MiB; obejmuje środowisko .NET, migawki, kod i pamięć podręczną, nie jest to pomiar wyłącznie dokumentu.

Odtworzenie pomiaru: `dotnet run --project tests/Paintly.Tests -c Release --no-build -- --performance`. Raport JSON trafia do ignorowanego `tests/artifacts`.

## Kontrola funkcji i układu

- Kompilacja Release i pełny zestaw testów Build 261230026: 0 błędów, 0 ostrzeżeń; `ALL CHECKS PASSED`, `UI CHECKS PASSED`.
- Testy kontrolek działają w osobnym procesie Avalonia.Headless, aby zapewnić stały wątek UI.
- Symulowane skalowania 100/125/150/200%, układ pionowy i poziomy oraz oba motywy: przechodzą. Nie jest to fizyczna macierz monitorów Windows ani test digitizera.
- Trwałe ustawienia (`%LOCALAPPDATA%\Paintly\settings.json`), lokalizacja PL/EN, motywy Dark/Light/System, paleta i About są pokryte testami automatycznymi; zrzuty `main-en.png`, `main-light.png`, `about.png`, `about-dark.png` i `about-narrow.png` odświeżono dla RC.
- Wcześniejsza kontrola zwykłego okna Windows dotyczyła wcześniejszej paczki beta. Po przebudowie RC wymagane jest ponowne uruchomienie obu wariantów na Windows 11.
- Brak instalatora, podpisu cyfrowego i automatycznej aktualizacji. Ustawienia są utrwalane lokalnie.
- Nacisk, dotyk, położenie dłoni i odwracanie rysika wymagają próby sprzętowej: [SURFACE-TESTS.md](SURFACE-TESTS.md).

## Otwarte punkty przed RTM

1. Uruchomienie obu wariantów RC na Windows 11 i kontrola ikony EXE, logo, dialogów, zapisu/otwarcia i ustawień.
2. Próby sprzętowe Surface Go 2.
3. Wybór zakresu RTM i formatów instalatorów (`.exe`/`.msi`) przez właściciela.
4. Ostateczna dokumentacja RTM i ewentualne wydanie GitHub Release dopiero po wyraźnej zgodzie właściciela.


## Porządkowanie paczek (01.01.2027)

- `artifacts/` (paczki testowe) zawiera aktualny build `270101015` oraz maksymalnie dwie poprzednie: `270101014` i `270101013`.
- `Releases/` zawiera aktualną finalną paczkę `270101015` (foldery + ZIP-y) oraz poprzednią `261230034`.
- Wcześniej usunięto starsze buildy testowe i niepełne paczki.
