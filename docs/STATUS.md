# Stan projektu Paintly

Aktualizacja z 08.11.2026.

## Obecny stan

Etapy 1–4 oraz poprawki 3.1 są zaakceptowane. Etap 4 wraz z poprawionym aerografem i tuszem zapisano na GitHub przed rozpoczęciem etapu 5: commit [436e892](https://github.com/baciany/Paintly/commit/436e892).

Etap 5 dodaje: nacisk rysika zmieniający grubość pędzli, ołówka i gumki; opcjonalne rysowanie palcem; domyślne przesuwanie jednym palcem; przesuwanie i pinch-to-zoom dwoma palcami; ograniczanie kontaktów dłoni; tymczasową gumkę odwróconego rysika. Dołożenie drugiego palca anuluje podgląd śladu, a gesty zachowują piksele i historię. Ustawienia są dostępne także w osobnym oknie kompaktowego układu.

Użytkownik zaakceptował etap 5 i wyraźnie odłożył próby sprzętowe na koniec. Etap 5 zapisano przed rozpoczęciem kolejnego etapu: [28852af](https://github.com/baciany/Paintly/commit/28852af). Fizyczna próba Surface Go 2 / rysika pozostaje do wykonania według [SURFACE-TESTS.md](SURFACE-TESTS.md); nie deklarujemy jej wyniku.

Etap 6 i poprawki wersji 0.1.1 są przygotowane jako Release Candidate. Użytkownik zlecił końcowe pakowanie i zapis aktualnego stanu na GitHub. Zakres obejmuje szybsze wiadro i skan alfa importu, eksport BMP bez wywołania native na każdy piksel, poprawki kontrolek, Cały obraz / Ctrl+0, własny kolor HEX oraz obsługę szybkich kresek i ukrywanie kursora rysika. Szczegóły wyników: [RELEASE-CHECKS.md](RELEASE-CHECKS.md).

Aktualna lokalna paczka to `Releases/Pixicon-0.1.1/App/Paintly.exe`, ze skrótem `Releases/Pixicon-0.1.1/Paintly.lnk`. Folder Pixicon został wskazany przez użytkownika; nazwa w projekcie i numer wersji pozostają Paintly 0.1.1. Konfiguracja Release, Windows x64, framework dependent; wymagany .NET Runtime 10.0 x64 (Microsoft.NETCore.App, minimum 10.0.0 lub zgodna aktualizacja 10.0.x). Zastępuje wcześniejsze paczki ZIP z dołączonym runtime. Paczka pozostaje lokalna, poza repozytorium.

Etap 3.1 został zaakceptowany i zapisany w prywatnym repozytorium GitHub. Dopracowanie wyglądu i końcowe pakowanie wykonano w etapie 6; dalsze zmiany zależą od oceny użytkownika.

Poprawki etapu 4 (02.11): aerograf ma miękką mgiełkę pod drobnym rozpryskiem, dzięki czemu krycie daje wyraźną różnicę także na oddalonym płótnie. Tusz imituje ślad pióra: cienkie ruchy w górę, pełniejsze w dół, płynne przejścia i delikatny początek. To charakterystyka kierunkowa dla myszy; nie jest pomiarem nacisku rysika. Poprawki są częścią zaakceptowanego etapu 4.

## Następny etap

Ocena Release Candidate i fizyczne próby nacisku/dotyku na Surface. Do pierwszej aktualizacji zapisano poprawę opóźnienia rysika, przebudowę UI i bogatszą paletę. Zlecenie końcowego pakowania nie oznacza rozpoczęcia tych poprawek.

### Poprawki rysika w wersji 0.1.1

- Test odtworzył zgubienie drugiej kreski, gdy nowy kontakt rysika wypadał przed zakończeniem zapisu poprzedniej. Zatwierdzenie kreski rysika odbywa się teraz przed obsługą następnego kontaktu. Test dwóch szybkich kresek przechodzi po poprawce.
- Nad płótnem rysik chowa ikonę narzędzia i okrąg rozmiaru. Ruch myszy przywraca jej kursor.
- Wersja 0.1.1 ma status Release Candidate. Próba na Surface ma potwierdzić, czy zgłoszone pomijanie ruchów ustąpiło; poprawa opóźnienia śladu pozostaje osobnym zaplanowanym zadaniem.

Szczegóły prób i kolejne wyniki zbieramy w [SURFACE-TESTS.md](SURFACE-TESTS.md).

### Pierwsza aktualizacja — zaplanowana, nierozpoczęta

Na podstawie uwag użytkownika z 06.11.2026 zapisano kolejność prac:

1. Zmniejszyć odczuwalne opóźnienie śladu rysika i poprawić płynność. Punktem odniesienia jest natychmiastowe, przyjemne rysowanie w OneNote. Przyczyna opóźnienia w Paintly nie została jeszcze ustalona.
2. Przebudować interfejs na nowocześniejszy, wymienić ikony i poprawić ucięte elementy suwaków oraz pozostałe niedoróbki układu.
3. Wzbogacić dolną paletę i udostępnić z niej wizualny wybór dowolnego koloru.

Zakres i kryteria odbioru są w [PLAN.md](PLAN.md#pierwsza-aktualizacja--plan-po-testach-użytkownika-06112026). Zapisano plan; nie rozpoczęto implementacji. Numer wersji pierwszej aktualizacji nie został ustalony.

## Zasada dalszej publikacji

08.11.2026 użytkownik wyraźnie zlecił przygotowanie Release Candidate i aktualizację GitHub. Przed zapisem przeprowadzono kompilację Release (0 błędów i ostrzeżeń) oraz pełny zestaw Paintly.Checks, w tym osobny proces testów UI. Wszystkie testy przeszły. Skrypt publikowania potwierdził EXE x64, zależność od zewnętrznego .NET oraz cel, katalog roboczy i ikonę skrótu. Wyniki sprzętowe i zaplanowany remake UI pozostają otwarte.

Po publikacji przeniesiono do Kosza foldery bin/obj obu projektów, poprzednią paczkę `Releases/Paintly-0.1.1` oraz lokalny folder pomocniczy artifacts. Sprawdzono granice ścieżek i brak plików śledzonych przez Git w usuwanych folderach. Końcowa kontrola po porządkowaniu potwierdziła zachowanie nowej paczki, 45 plików w App, osadzoną ikonę EXE i poprawny skrót. Źródła, dokumentacja, konfiguracja i repozytorium zostały zachowane.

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
