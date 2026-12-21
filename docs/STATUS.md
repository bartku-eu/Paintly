# Stan projektu Paintly

Aktualizacja z 05.12.2026.

## Obecny stan

Projekt jest w fazie **Beta**. Wersja: **0.4.0-beta.1** (kontynuacja linii 0.1.x; wcześniejsze etykiety „RC” dla 0.1.1 zostały znormalizowane do fazy Beta bez resetowania numeru).

Etapy 1–6 są ukończone i opisane w [PLAN.md](PLAN.md). Repozytorium zostało przekształcone według standardu z `Projects/Agents Standard Developement Workflow`:

- dokumenty standardu w katalogu głównym: `AGENTS.md`, `Project.md`, `Release.md`, `Structure.md`, `Github.md`, `Design.md`, `START-PROJECT.prompt.md`;
- assety w `assets/` (`icons/paintly.ico`, `images/logo.png`, `icon.png` dla OpenCode);
- skrypty i materiały pakowania w `tools/`;
- testy w `tests/Paintly.Tests` zamiast `tests/Paintly.Checks`;
- paczka rozwojowa jako folder `artifacts/Paintly-<wersja>/` bez `App/` i bez ZIP-a (w `artifacts/` zachowywane są 3 najnowsze buildy);
- EXE, biblioteki i pliki runtime w katalogu głównym paczki, branding w `assets/`, instrukcja, notices i licencje obok;
- skrót `Paintly.lnk` w folderze paczki, wskazujący `Paintly.exe`.

Szczegóły układu i świadomych odstępstw: [Project.md](../Project.md) §5.6 i §15.

## Weryfikacja transformacji

- `dotnet build Paintly.sln -c Release` — 0 błędów, 0 ostrzeżeń.
- `dotnet run --project tests/Paintly.Tests -c Release` — wszystkie testy, w tym izolowany proces UI, przeszły.
- Zrzuty headless są identyczne z poprzednimi; logo i ikona ładowane z `assets/` działają.
- Paczka `artifacts/Paintly-0.4.0-beta.1/` sprawdzona pod kątem EXE x64, braku `App/`, zależności od systemowego .NET Runtime i obecności `assets/`; skrót `.lnk` jest tworzony przez `tools/Publish-Windows.ps1` na Windows.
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
