# Stan projektu Paintly

Aktualizacja: 30.10.2026.

## Obecny stan

Zaimplementowano etapy 1–3 oraz poprawki 3.1: interfejs Avalonia, raster SkiaSharp, pliki, klasyczne narzędzia, historię, zaznaczenia, schowek, transformacje, dodatkowe figury i poprawki wygody. Ostatnie zmiany obejmują podgląd samego tekstu, ograniczenie migania po pociągnięciu, kompaktowy i ręcznie zwijany pasek narzędzi, niższą stopkę oraz spójne logo i belki okien.

Etap 3.1 został zaakceptowany przez użytkownika poleceniem rozpoczęcia następnego etapu. Zaakceptowany stan jest zapisany w prywatnym repozytorium GitHub. Dopracowanie wizualne pozostaje na końcową fazę projektu.

## Następny etap

Etap 4 — pędzle artystyczne, interpolacja i stabilizacja. Nie został rozpoczęty.

## Zasada dalszej publikacji

Podczas pracy zmiany pozostają lokalnie. Kiedy użytkownik zaakceptuje etap i poprosi o przejście do następnego, zaakceptowany stan należy najpierw sprawdzić, zapisać commitem i wysłać do GitHub. Dopiero później rozpoczyna się następny etap. Osobna prośba o wysłanie zmian również upoważnia do publikacji.

## Kontrola przed pierwszym zapisem GitHub

- Kompilacja Release: poprawna, 0 błędów i 0 ostrzeżeń.
- Zestaw Paintly.Checks: wszystkie testy przeszły.
- Ograniczenia sprzętowe, DPI i rysika pozostają opisane w README.md oraz docs/PLAN.md.
