<p align="center"><img src="assets/images/logo.png" width="128" alt="Paintly"></p>

<h1 align="center">Paintly</h1>

<p align="center">
  <strong>PL:</strong> Offline'owy desktopowy edytor rastrowy dla Windows — pędzle, kształty, tekst, zaznaczenia oraz obsługa rysika i dotyku.<br />
  <strong>EN:</strong> Offline desktop raster painting application for Windows — brushes, shapes, text, selections and pen/touch input.
</p>

<p align="center">
  Status: <strong>Beta</strong> · Build <strong>261225025</strong> · Windows x64 · framework-dependent
</p>

## Zrzuty ekranu / Screenshots

Zrzuty z rzeczywistych kontrolek Avalonia w trybie headless (bez systemowej ramki okna) / Headless renders of the real Avalonia controls (without the native window frame). Pełna galeria / full gallery: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

| Główne okno / Main window | Główne okno — ciemny / Dark |
| :---: | :---: |
| ![Paintly main window](docs/screenshots/main-slim.png) | ![Paintly main window dark](docs/screenshots/main-slim-dark.png) |

| Narzędzie Wiadro / Bucket tool | Narzędzie Tekst / Text tool |
| :---: | :---: |
| ![Bucket tool](docs/screenshots/slim-bucket.png) | ![Text tool](docs/screenshots/slim-text.png) |

| Układ kompaktowy / Compact layout | Ustawienia / Settings |
| :---: | :---: |
| ![Compact layout](docs/screenshots/main-compact.png) | ![Settings popup](docs/screenshots/settings-popup.png) |

## Funkcje / Features

### Polski

- **Malowanie:** pędzle z rozmiarem, kryciem i stabilizacją, wiadro z tolerancją, magiczna różdżka, pipeta, kształty, tekst oraz gumka.
- **Zaznaczenia:** lasso, prostokąt, przenoszenie i przekształcanie zaznaczenia, kadrowanie, przezroczyste tło.
- **Tekst:** edytowalne pola tekstowe z ramką i uchwytami, zawijanie, czcionka, rozmiar, pogrubienie i kursywa.
- **Obrazy i kolory:** otwieranie i zapisywanie obrazów (m.in. PNG, BMP), przezroczystość, pełna paleta kolorów z HEX, siatka kolorów, zoom.
- **Interfejs:** ciemny motyw, kompaktowe paski narzędzi, ukrywany prawy panel ustawień, skróty klawiszowe.
- **Wejście:** mysz, rysik (w tym nacisk na Surface Go 2) i dotyk; pełna weryfikacja sprzętowa należy do użytkownika.

### English

- **Painting:** brushes with size, opacity and stabilisation, bucket fill with tolerance, magic wand, eyedropper, shapes, text and eraser.
- **Selections:** lasso, rectangle, move and transform selection, crop, transparent background.
- **Text:** editable text boxes with frame and handles, wrapping, font, size, bold and italic.
- **Images:** open/save images (PNG, BMP and more), transparency, full colour picker with HEX, colour palette, zoom.
- **Interface:** dark theme, compact tool rails, hideable right settings panel, keyboard shortcuts.
- **Input:** mouse, pen (including pressure on Surface Go 2) and touch; full hardware verification remains with the owner.

## Technologia / Tech stack

| Obszar / Area | Szczegóły / Details |
| --- | --- |
| Język / Language | C# / .NET 10 |
| UI | Avalonia 12.1.4, Fluent Theme |
| Grafika / Graphics | SkiaSharp 3.119.4 |
| Platforma / Platform | Windows x64 (Surface Go 2 at 150% scaling) |
| Build | `YYMMDDNNN` w `build-state.json`; obecnie / current `Beta · Build 261225025` |

## Budowanie i testy / Build and tests

```powershell
dotnet build Paintly.sln -c Release
dotnet run --project tests/Paintly.Tests -c Release
dotnet run --project tests/Paintly.Tests -c Release -- --screenshot
```

**PL:** Standardowy pakiet testowy: `pwsh -NoProfile -File tools/Build.ps1 -Publish` — buduje, uruchamia testy i tworzy folder `artifacts/Paintly-Beta-<BuildID>/` (framework-dependent, wymaga .NET Runtime 10.0 x64; bez ZIP-a i instalatora). Skrót `.lnk` jest tworzony tylko na Windows. `Releases/` jest zarezerwowane dla zatwierdzonych paczek milestonowych.

**EN:** Standard test package: `pwsh -NoProfile -File tools/Build.ps1 -Publish` — builds, runs tests and creates `artifacts/Paintly-Beta-<BuildID>/` (framework-dependent, requires .NET Runtime 10.0 x64; no ZIP or installer). The `.lnk` shortcut is created on Windows only. `Releases/` is reserved for approved milestone packages.

## Ograniczenia / Limitations

- **PL:** Brakuje m.in. ostatnich plików, autosave/odzyskiwania, opcji eksportu, siatki pikseli, obrotu widoku/linijek i kart wielu dokumentów. Nacisk rysika, gesty dotyku i odrzucanie dłoni wymagają weryfikacji na Surface Go 2. Brak instalatora, podpisu kodu i auto-update.
- **EN:** Recent files, autosave/recovery, export options, pixel grid, view rotation/rulers and multi-document tabs are not implemented yet. Pen pressure, touch gestures and palm rejection still require verification on the Surface Go 2. No installer, code signing or auto-update yet.

## Dokumentacja / Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/STATUS.md](docs/STATUS.md) · [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md)

## Licencja / License

MIT — zobacz [LICENSE](LICENSE). / MIT — see [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
