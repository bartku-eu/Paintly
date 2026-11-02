# Stan projektu Paintly

Aktualizacja: 02.11.2026.

## Obecny stan

Etapy 1–4 oraz poprawki 3.1 są zaakceptowane. Etap 4 wraz z poprawionym aerografem i tuszem zapisano na GitHub przed rozpoczęciem etapu 5: commit [436e892](https://github.com/baciany/Paintly/commit/436e892).

Etap 5 jest zaimplementowany lokalnie: nacisk rysika zmienia grubość pędzli, ołówka i gumki; opcjonalne rysowanie palcem; domyślne przesuwanie jednym palcem; przesuwanie i pinch-to-zoom dwoma palcami; ograniczanie kontaktów dłoni; tymczasowa gumka odwróconego rysika. Dołożenie drugiego palca anuluje podgląd śladu, a gesty zachowują piksele i historię. Ustawienia są dostępne także w osobnym oknie kompaktowego układu.

Implementacja i automatyczne testy etapu 5 są gotowe. Użytkownik zaakceptował etap 5 poleceniem rozpoczęcia etapu 6 i wyraźnie odłożył próby sprzętowe na koniec. Stan etapu 5 zapisujemy na GitHub przed implementacją etapu 6. Fizyczna próba Surface Go 2 / rysika pozostaje do wykonania według [SURFACE-TESTS.md](SURFACE-TESTS.md); nie deklarujemy jej wyniku.

Etap 3.1 został zaakceptowany przez użytkownika poleceniem rozpoczęcia następnego etapu. Zaakceptowany stan jest zapisany w prywatnym repozytorium GitHub. Dopracowanie wizualne pozostaje na końcową fazę projektu.

Poprawki etapu 4 (02.11): aerograf ma miękką mgiełkę pod drobnym rozpryskiem, dzięki czemu krycie daje wyraźną różnicę także na oddalonym płótnie. Tusz imituje ślad pióra: cienkie ruchy w górę, pełniejsze w dół, płynne przejścia i delikatny początek. To charakterystyka kierunkowa dla myszy; nie jest pomiarem nacisku rysika. Poprawki są częścią zaakceptowanego etapu 4.

## Następny etap

Etap 6 — optymalizacja, dopracowanie, testy i paczka Windows — został zlecony. Rozpoczyna się po zapisaniu etapu 5 na GitHub. Zmiany tego etapu pozostaną lokalne do akceptacji. Próby nacisku i dotyku na Surface pozostają na koniec, zgodnie z decyzją użytkownika.

## Zasada dalszej publikacji

Podczas pracy zmiany pozostają lokalnie. Kiedy użytkownik zaakceptuje etap i poprosi o przejście do następnego, zaakceptowany stan należy najpierw sprawdzić, zapisać commitem i wysłać do GitHub. Dopiero później rozpoczyna się następny etap. Osobna prośba o wysłanie zmian również upoważnia do publikacji.

## Kontrola etapu 4

- Kompilacja Release: poprawna, 0 błędów i 0 ostrzeżeń.
- Zestaw Paintly.Checks: wszystkie testy przeszły.
- Regresje poprawek: widoczność aerografu przy zoomie 35%, krycie 20/50/100% przy rozmiarach 8–150 px, miękki brzeg, cienkie i grube kreski pióra oraz niezależność ich szerokości od częstości zdarzeń.
- Kontrola okna Windows: wybór aerografu i kredki, zmiana stabilizacji na 85%, rysowanie i pojedyncze cofnięcie, przewinięcie menu do kaligrafii i rysowanie stalówką.
- Wygenerowano i obejrzano porównanie śladów oraz raport CPU dla rastra 1920×1280. To pomiar na bieżącym komputerze, bez zatwierdzenia i interfejsu; nie jest testem Surface Go.
- Ograniczenia sprzętowe, DPI i rysika pozostają opisane w README.md oraz docs/PLAN.md.

## Weryfikacja etapu 5

- Kompilacja Release: 0 błędów i ostrzeżeń; wszystkie dotychczasowe i nowe testy Paintly.Checks przeszły.
- Testy rastra: nacisk wszystkich pędzli, płynne zmiany nacisku, stały rozmiar myszy i bezpieczna obsługa brakujących próbek.
- Automatyczne testy rzeczywistych kontrolek Avalonia.Headless: pan, pinch z kotwicą, gesty bez historii, drugi palec anulujący rysowanie, rysowanie jednym palcem, wiadro bez przypadkowego wypełnienia przy geście, priorytet rysika i odwrócona gumka.
- Testy układu pionowego i poziomego oraz symulowanego skalowania 150%.
- Kontrola zwykłego okna Windows: nowe ustawienia, przełącznik palca, rysowanie myszą i cofanie, zmniejszenie okna i osobne ustawienia z dopasowaną belką.
- Fizyczne naciski, gesty, sterownik Surface oraz rozpoznawanie dłoni: nadal do sprawdzenia na urządzeniu.
