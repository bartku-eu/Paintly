<p align="center"><img src="assets/images/logo.png" width="128" alt="Paintly"></p>

<h1 align="center">Paintly</h1>

<p align="center">
  Offline'owy desktopowy edytor rastrowy dla Windows — pędzle, kształty, tekst, zaznaczenia oraz obsługa rysika i dotyku.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230025</strong> · Windows x64 · framework-dependent + self-contained
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Kandydat RC

Build `261230025` to kandydat wydania (RC) dla Windows x64. Dwa warianty paczki są przygotowane lokalnie w `Releases/Paintly-RC-261230025/` (folder nie jest commitowany do Git i nie jest wydaniem GitHub Releases):

| Folder | Wymagania środowiska |
| --- | --- |
| `windows-x64-fd` | Framework-dependent: wymaga zainstalowanego .NET Runtime 10.0 x64 (`Microsoft.NETCore.App` 10.0.0 lub zgodna aktualizacja 10.0.x). |
| `windows-x64-sc` | Self-contained: zawiera wymagany .NET 10 runtime; nie wymaga instalowania .NET. |

Zachowaj cały folder paczki razem z `assets/` i `licenses/`, a następnie uruchom `Paintly.exe`. Paczki przygotowane na Linux nie zawierają skrótu `Paintly.lnk`; na Windows można utworzyć skrót ręcznie. Kompilacja i testy automatyczne przebiegły na Linux. Uruchomienie natywnego EXE na Windows, skalowanie ekranu, rzeczywiste zachowanie rysika i dotyku oraz próby na Surface Go 2 nadal wymagają weryfikacji właściciela.

## Zrzuty ekranu

Zrzuty z rzeczywistych kontrolek Avalonia w trybie headless (bez systemowej ramki okna). Pełna galeria: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

| Główne okno | Główne okno — ciemny |
| :---: | :---: |
| ![Główne okno Paintly](docs/screenshots/main-slim.png) | ![Główne okno Paintly w ciemnym motywie](docs/screenshots/main-slim-dark.png) |

| Narzędzie Wiadro | Narzędzie Tekst |
| :---: | :---: |
| ![Narzędzie Wiadro](docs/screenshots/slim-bucket.png) | ![Narzędzie Tekst](docs/screenshots/slim-text.png) |

| Układ kompaktowy | Ustawienia |
| :---: | :---: |
| ![Układ kompaktowy](docs/screenshots/main-compact.png) | ![Okno ustawień](docs/screenshots/settings-popup.png) |

| O programie — jasny | O programie — ciemny |
| :---: | :---: |
| ![Panel O programie w jasnym motywie](docs/screenshots/about.png) | ![Panel O programie w ciemnym motywie](docs/screenshots/about-dark.png) |

## Funkcje

- **Malowanie:** rodzina pędzli z rozmiarem, kryciem i stabilizacją; wiadro z tolerancją; magiczna różdżka; pipeta z kolorem pomocniczym pod prawym przyciskiem; kształty; edytowalny tekst; gumka; złoty i tęczowy styl malowania.
- **Zaznaczenia i schowek:** zaznaczenie prostokątne i lasso, przesuwanie z trybem przezroczystego tła, kadrowanie, obrót, odbicie, skalowanie, kopiowanie, wycinanie, wklejanie, cofanie i ponawianie z ograniczoną historią.
- **Tekst:** edytowalne pola tekstowe z przerywaną ramką i uchwytami, zawijanie, czcionka, rozmiar, pogrubienie, kursywa, krycie i kolor.
- **Obrazy:** otwieranie i zapis PNG z przezroczystością, JPEG i BMP na białym tle oraz WebP; zapis atomowy zachowuje stan niezapisanych zmian przy błędzie.
- **Interfejs:** lokalizacja PL/EN, motyw Dark/Light/System, trwałe ustawienia i presety narzędzi w `%LOCALAPPDATA%\Paintly\settings.json`, własne i ostatnie kolory, paleta z HEX, dwupanelowe okno „O programie” z osobnymi polami Wersja i Build, aktywnymi linkami Strona internetowa/GitHub, nieaktywnymi slotami Facebook/X „wkrótce” i responsywnym układem pionowym, belki tytułu i stopki po 36 DIP, nazwa dokumentu z kropką niezapisanych zmian w belce tytułu, kompaktowe paski slim 48 DIP, ukrywany prawy panel ustawień i skróty klawiszowe.
- **Wejście:** mysz, nacisk rysika, odrzucanie dłoni, opcjonalne rysowanie palcem oraz dwupalcowe przesuwanie i powiększanie.

## Technologia

| Obszar | Szczegóły |
| --- | --- |
| Język | C# / .NET 10 |
| UI | Avalonia 12.1.4, Fluent Theme |
| Grafika | SkiaSharp 3.119.4 |
| Platforma | Windows x64 (Surface Go 2 przy skalowaniu 150%) |
| Build | `YYMMDDNNN` w `build-state.json`; obecnie `RC · Build 261230025` |

## Budowanie i testy

```powershell
pwsh -NoProfile -File tools/Build.ps1 -Publish   # kompilacja + testy + artifacts/Paintly-RC-<BuildID>/
pwsh -NoProfile -File tools/Publish-RC.ps1       # kompilacja + testy + Releases/Paintly-RC-<BuildID>/ (fd + sc)
dotnet run --project tests/Paintly.Tests -c Release --no-build -- --screenshot
```

`Build.ps1` przydziela nowy Build ID `YYMMDDNNN`, zapisuje go w `build-state.json` i zachowuje w `artifacts/` aktualną paczkę testową oraz maksymalnie dwie poprzednie. `Publish-RC.ps1` tworzy folder milowy RC dla Windows x64 z wariantami framework-dependent i self-contained. `artifacts/` służy do paczek testowych, a `Releases/` jest zarezerwowane dla finalnych paczek gotowych do publikacji i również zachowuje tylko aktualną plus maksymalnie dwie poprzednie.

## Ograniczenia

- Brakuje m.in. ostatnich plików, autosave/odzyskiwania, opcji eksportu, siatki pikseli, obrotu widoku/linijek i kart wielu dokumentów.
- Uruchomienie natywnego EXE na Windows, skalowanie ekranu oraz nacisk rysika, gesty dotyku i odrzucanie dłoni na Surface Go 2 nadal wymagają weryfikacji właściciela.
- Brak instalatora, podpisu kodu i auto-update; dla tego RC nie opublikowano wydania GitHub Releases.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/STATUS.md](docs/STATUS.md) · [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md)

## Licencja

MIT — zobacz [LICENSE](LICENSE).

© 2026 BARTKU.EU · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
