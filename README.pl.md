<p align="center"><img src="assets/images/logo.png" width="128" alt="Paintly"></p>

<h1 align="center">Paintly</h1>

<p align="center">
  Offline'owy desktopowy edytor rastrowy dla Windows — pędzle, kształty, tekst, zaznaczenia oraz obsługa rysika i dotyku.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>270101015</strong> · Windows x64 · paczki ZIP w GitHub Releases
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Wydania

Aktualny kandydat wydania (RC) dla Windows x64 to **Build `270101015`**. Zawiera niskolatencyjną ścieżkę renderowania Windows i kafelkowy cache płótna dla płynniejszego rysowania rysikiem. Obie paczki ZIP są opublikowane na [stronie GitHub Releases](https://github.com/bartku-eu/Paintly/releases/tag/rc-270101015):

| Paczka | Tryb publikacji | Wymagania środowiska |
| --- | --- | --- |
| [`Paintly-RC-270101015-windows-x64-framework-dependent-requires-dotnet-10.zip`](https://github.com/bartku-eu/Paintly/releases/download/rc-270101015/Paintly-RC-270101015-windows-x64-framework-dependent-requires-dotnet-10.zip) | Framework-dependent (45 plików) | Wymaga zainstalowanego .NET Runtime 10.0 x64 (`Microsoft.NETCore.App` 10.0.0 lub zgodna aktualizacja 10.0.x). |
| [`Paintly-RC-270101015-windows-x64-self-contained-includes-dotnet-10.zip`](https://github.com/bartku-eu/Paintly/releases/download/rc-270101015/Paintly-RC-270101015-windows-x64-self-contained-includes-dotnet-10.zip) | Self-contained (232 pliki) | Zawiera .NET 10 runtime; nie wymaga instalowania .NET. |

Rozpakuj ZIP, zachowaj cały folder razem z `assets/` i `licenses/`, a następnie uruchom `Paintly.exe`. Paczki przygotowane na Linux nie zawierają skrótu `Paintly.lnk`; na Windows można utworzyć skrót ręcznie. Kompilacja i testy automatyczne przebiegły na Linux. Uruchomienie natywnego EXE na Windows, skalowanie ekranu, rzeczywiste zachowanie rysika i dotyku oraz próby na Surface Go 2 nadal wymagają weryfikacji właściciela.

Testowe paczki rozwojowe pozostają w `artifacts/` (aktualna plus maksymalnie dwie poprzednie). `Releases/` zawiera finalne foldery paczek gotowych do publikacji oraz pliki ZIP.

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
| Build | `YYMMDDNNN` w `build-state.json`; obecnie `RC · Build 270101015` |

## Budowanie i testy

```powershell
pwsh -NoProfile -File tools/Build.ps1 -Publish   # kompilacja + testy + artifacts/Paintly-RC-<BuildID>/
pwsh -NoProfile -File tools/Publish-RC.ps1       # finalna paczka do publikacji w Releases, tylko na wyraźne zlecenie
dotnet run --project tests/Paintly.Tests -c Release --no-build -- --screenshot
```

`Build.ps1` przydziela nowy Build ID `YYMMDDNNN`, zapisuje go w `build-state.json` i zachowuje w `artifacts/` aktualną paczkę testową oraz maksymalnie dwie poprzednie. `artifacts/` służy do rutynowych paczek testowych. `Releases/` jest zarezerwowane dla finalnych paczek gotowych do publikacji i nie jest ruszane, dopóki nie zostanie to wyraźnie zlecone.

## Ograniczenia

- Brakuje m.in. ostatnich plików, autosave/odzyskiwania, opcji eksportu, siatki pikseli, obrotu widoku/linijek i kart wielu dokumentów.
- Uruchomienie natywnego EXE na Windows, skalowanie ekranu oraz nacisk rysika, gesty dotyku i odrzucanie dłoni na Surface Go 2 nadal wymagają weryfikacji właściciela.
- Brak instalatora, podpisu kodu i auto-update; dla tego RC nie opublikowano wydania GitHub Releases.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/STATUS.md](docs/STATUS.md) · [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md)

## Licencja

MIT — zobacz [LICENSE](LICENSE).

© 2026 BARTKU.EU · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
