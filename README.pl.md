<p align="center"><img src="assets/images/logo.png" width="128" alt="Paintly"></p>

<h1 align="center">Paintly</h1>

<p align="center">
  Offline'owy desktopowy edytor rastrowy dla Windows — pędzle, kształty, tekst, zaznaczenia oraz obsługa rysika i dotyku.
</p>

<p align="center">
  Status: <strong>Beta</strong> · Build <strong>261230015</strong> · Windows x64 · framework-dependent
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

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

## Funkcje

- **Malowanie:** pędzle z rozmiarem, kryciem i stabilizacją, wiadro z tolerancją, magiczna różdżka, pipeta, kształty, tekst oraz gumka.
- **Zaznaczenia:** lasso, prostokąt, przenoszenie i przekształcanie zaznaczenia, kadrowanie, przezroczyste tło.
- **Tekst:** edytowalne pola tekstowe z ramką i uchwytami, zawijanie, czcionka, rozmiar, pogrubienie i kursywa.
- **Obrazy i kolory:** otwieranie i zapisywanie obrazów (m.in. PNG, BMP), przezroczystość, pełna paleta kolorów z HEX, siatka kolorów, zoom.
- **Interfejs:** ciemny motyw, belki tytułu i stopki po 36 DIP, nazwa dokumentu z kropką niezapisanych zmian w belce tytułu, ikona dopasowania obrazu w stopce, kompaktowe 48 DIP paski slim ze wspólną skalą ikon 16 DIP, ukrywany prawy panel ustawień, skróty klawiszowe.
- **Wejście:** mysz, rysik (w tym nacisk na Surface Go 2) i dotyk; pełna weryfikacja sprzętowa należy do użytkownika.

## Technologia

| Obszar | Szczegóły |
| --- | --- |
| Język | C# / .NET 10 |
| UI | Avalonia 12.1.4, Fluent Theme |
| Grafika | SkiaSharp 3.119.4 |
| Platforma | Windows x64 (Surface Go 2 przy skalowaniu 150%) |
| Build | `YYMMDDNNN` w `build-state.json`; obecnie `Beta · Build 261230015` |

## Budowanie i testy

```powershell
dotnet build Paintly.sln -c Release
dotnet run --project tests/Paintly.Tests -c Release
dotnet run --project tests/Paintly.Tests -c Release -- --screenshot
```

Standardowy pakiet testowy: `pwsh -NoProfile -File tools/Build.ps1 -Publish` — buduje, uruchamia testy i tworzy folder `artifacts/Paintly-Beta-<BuildID>/` (framework-dependent, wymaga .NET Runtime 10.0 x64; bez ZIP-a i instalatora). Skrót `.lnk` jest tworzony tylko na Windows. `Releases/` jest zarezerwowane dla zatwierdzonych paczek milestonowych.

## Ograniczenia

- Brakuje m.in. ostatnich plików, autosave/odzyskiwania, opcji eksportu, siatki pikseli, obrotu widoku/linijek i kart wielu dokumentów. Nacisk rysika, gesty dotyku i odrzucanie dłoni wymagają weryfikacji na Surface Go 2. Brak instalatora, podpisu kodu i auto-update.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/STATUS.md](docs/STATUS.md) · [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md)

## Licencja

MIT — zobacz [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
