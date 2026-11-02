# Stan projektu Paintly

Aktualizacja: 02.11.2026.

## Obecny stan

Zaimplementowano i zaakceptowano etapy 1–4, w tym poprawki 3.1. Etap 4 dodaje tusz, marker, aerograf, kredkę, pastel, uproszczoną akwarelę i kaligrafię oraz interpolację i stabilizację 0–100%. Aerograf zagęszcza kolor podczas przytrzymania. Wszystkie pędzle obsługują podgląd, zaznaczenia, krycie i historię. Użytkownik zaakceptował etap 4 poleceniem rozpoczęcia etapu 5. Zaakceptowany stan zapisujemy na GitHub przed implementacją etapu 5.

Etap 3.1 został zaakceptowany przez użytkownika poleceniem rozpoczęcia następnego etapu. Zaakceptowany stan jest zapisany w prywatnym repozytorium GitHub. Dopracowanie wizualne pozostaje na końcową fazę projektu.

Poprawki etapu 4 (02.11): aerograf ma miękką mgiełkę pod drobnym rozpryskiem, dzięki czemu krycie daje wyraźną różnicę także na oddalonym płótnie. Tusz imituje ślad pióra: cienkie ruchy w górę, pełniejsze w dół, płynne przejścia i delikatny początek. To charakterystyka kierunkowa dla myszy; nie jest pomiarem nacisku rysika. Poprawki są częścią zaakceptowanego etapu 4.

## Następny etap

Etap 5 — dotyk, rysik i adaptacyjny interfejs. Zlecony przez użytkownika; rozpoczyna się po zapisaniu etapu 4 na GitHub. Zmiany etapu 5 pozostaną lokalne do jego akceptacji.

## Zasada dalszej publikacji

Podczas pracy zmiany pozostają lokalnie. Kiedy użytkownik zaakceptuje etap i poprosi o przejście do następnego, zaakceptowany stan należy najpierw sprawdzić, zapisać commitem i wysłać do GitHub. Dopiero później rozpoczyna się następny etap. Osobna prośba o wysłanie zmian również upoważnia do publikacji.

## Kontrola etapu 4

- Kompilacja Release: poprawna, 0 błędów i 0 ostrzeżeń.
- Zestaw Paintly.Checks: wszystkie testy przeszły.
- Regresje poprawek: widoczność aerografu przy zoomie 35%, krycie 20/50/100% przy rozmiarach 8–150 px, miękki brzeg, cienkie i grube kreski pióra oraz niezależność ich szerokości od częstości zdarzeń.
- Kontrola okna Windows: wybór aerografu i kredki, zmiana stabilizacji na 85%, rysowanie i pojedyncze cofnięcie, przewinięcie menu do kaligrafii i rysowanie stalówką.
- Wygenerowano i obejrzano porównanie śladów oraz raport CPU dla rastra 1920×1280. To pomiar na bieżącym komputerze, bez zatwierdzenia i interfejsu; nie jest testem Surface Go.
- Ograniczenia sprzętowe, DPI i rysika pozostają opisane w README.md oraz docs/PLAN.md.
