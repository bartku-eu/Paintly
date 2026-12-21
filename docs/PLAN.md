# Architektura i realizacja

## Analiza

Priorytety: responsywny raster, proste narzędzia, Surface Go 2 przy skalowaniu 150%, praca offline i jeden obraz bez warstw. Aktualny wygląd dokumentują zrzuty w [SCREENSHOTS.md](SCREENSHOTS.md); historyczny wzorzec graficzny nie jest już częścią repozytorium.

## Weryfikacja technologii — 27.10.2026

- Zainstalowany SDK .NET 10.0.402, target net10.0.
- Stabilne Avalonia.Desktop i Avalonia.Themes.Fluent 12.1.4; restore i build potwierdziły zgodność.
- Avalonia.Skia wnosi SkiaSharp 3.119.4 wraz z biblioteką natywną Windows. W etapie 2 jawne odwołanie do tej samej wersji należy dodać do modułu silnika.
- Proste MVVM oparte na INotifyPropertyChanged; na tym etapie CommunityToolkit i kontener DI nie dają korzyści.
- API nacisku i wielodotyku wymaga osobnej weryfikacji w etapie 5 oraz testów sprzętowych. Nie zakładamy dostępności nacisku ani niezawodnego palm rejection.

Źródła:
- https://docs.avaloniaui.net/docs/avalonia12-breaking-changes
- https://www.nuget.org/packages/Avalonia/12.1.4
- Lokalne `dotnet --info`, `dotnet list package --include-transitive`, kompilacja Release.

## Moduły

| Katalog | Odpowiedzialność |
|---|---|
| Views | AXAML, układ i obsługa zdarzeń wyłącznie widoku |
| ViewModels | stan narzędzia, ustawień i widoku |
| Models | metadane dokumentu; bitmapa i stan zmian od etapu 2 |
| Drawing | przyszły silnik SkiaSharp niezależny od kontrolek |
| Tools | przyszły wspólny interfejs narzędzi i osobne implementacje |
| Brushes | katalog pędzli, interpolacja drogi, stabilizacja i algorytmy tekstur |
| Services | przyszłe pliki, schowek i historia |
| Themes | style i zasoby motywów |
| Assets | lokalna ikona aplikacji |

Zostawiono katalogi przyszłych modułów z opisami zamiast nieaktywnych atrap implementacji. MainWindow obsługuje tylko zachowanie okna, adaptację układu i wybory UI. Logika rysowania nie będzie do niego dodawana.

## Etapy i kryteria zakończenia

1. **Szkielet i UI — wykonano.** Projekt, MVVM, układ, style, ikony, podgląd dokumentu, wybór ustawień, paleta, motywy, kompaktowy układ. Kompilacja i uruchomienie okna.
2. **Raster i pliki — wykonano.** Bitmapa dokumentu, osobny podgląd pociągnięcia, transformacja współrzędnych DPI/zoom, podstawowy pędzel, nowe dokumenty, otwieranie i zapis PNG. Operacje plikowe poza wątkiem UI, kontrola niezapisanych zmian. Test round-trip plików i wymiarów obrazu.
3. **Klasyczne narzędzia — wykonano.** Wspólny kontrakt i osobne implementacje: gumka, wiadro z tolerancją, pipeta, tekst, figury (linia, krzywa, prostokąt, zaokrąglony prostokąt, elipsa, trójkąt, strzałki, wielokąt), zaznaczenie prostokątne i swobodne, przesuwanie, kadrowanie. Schowek, historia ograniczona budżetem pamięci, rozmiar, obroty i odbicia. Format JPG/BMP/WebP po sprawdzeniu dostępnych kodeków. Testy zgodności operacji i undo/redo.
4. **Pędzle artystyczne — wykonano i zaakceptowano.** Tusz, marker, aerograf, kredka, pastel, uproszczona akwarela i kaligrafia. Interpolacja próbek, stabilizacja, przezroczystość i ograniczenie alokacji. Porównanie efektów i czasu renderowania.
5. **Dotyk i rysik — zaakceptowano implementację, próby sprzętowe odłożono na koniec.** Sprawdzenie API Avalonia, nacisk z bezpieczną wartością zastępczą, opcjonalne rysowanie palcem, pan dwoma palcami, pinch-to-zoom, rozróżnianie wejść i ograniczanie przypadkowych dotknięć w granicach API. Testy Surface Go 2 i orientacji.
6. **Optymalizacja i paczka Windows — Release Candidate 0.1.1.** Pomiary 1920×1080 i 3840×2160, historia i zwalnianie zasobów, responsywność ciężkich operacji, DPI 100/125/150/200%, testy regresji oraz paczka Windows offline. 08.11.2026 użytkownik zlecił końcowe pakowanie aktualnego stanu i zapis na GitHub. Fizyczna próba Surface pozostaje do wykonania.

## Pierwsza aktualizacja — plan po testach użytkownika (06.11.2026)

Zakres zapisany na prośbę użytkownika. Realizacja lokalna opisana w sekcji z 23.11.2026 była przygotowywana jako 0.1.2-beta.1; po przyjęciu standardu projekt przeszedł na **Paintly 0.2.0-beta.1** i nowy układ repozytorium/paczki. Stan czeka na akceptację.

1. **Priorytet: natychmiastowy i płynny ślad rysika.** Użytkownik zauważa delikatne opóźnienie śladu względem końcówki i brak płynności w porównaniu z OneNote na tym samym urządzeniu. Sprawdzić cały przebieg od próbek rysika do wyświetlenia śladu, wpływ stabilizacji i obciążenia renderowania, a następnie usunąć ustalone źródła opóźnienia. To osobne zgłoszenie od wcześniej poprawionego gubienia szybkich kresek. Kryterium odbioru: bezpośrednie, przyjemne rysowanie bez odczuwalnego ciągnięcia śladu za końcówką, ocenione przez użytkownika na urządzeniu. Zachować nacisk i ukrywanie ikon przy rysiku.
2. **Przebudowa interfejsu (remake).** Przygotować nowocześniejszy, spójny wygląd i nowy zestaw czytelnych ikon. Usunąć ucięte suwaki i ich elementy oraz inne problemy rozmieszczenia i przycinania kontrolek. Zweryfikować pełne i kompaktowe okno, pion/poziom oraz skalowanie 100/125/150/200%. Kryterium odbioru: wszystkie elementy mieszczą się i są dostępne, a nowy wygląd uzyskuje akceptację użytkownika.
3. **Bogatsza dolna paleta kolorów.** Rozszerzyć zestaw kolorów i dodać dostępny z dolnej palety wizualny wybór dowolnego koloru. Samo wpisywanie HEX nie spełnia tego wymagania. Kryterium odbioru: szybki wybór gotowej barwy oraz dowolnego koloru z wizualnego selektora, także w małym oknie.

Kolejność prac: najpierw opóźnienie rysika, następnie przebudowa UI wraz z paletą. Ten wpis jest planem pierwszej aktualizacji, nie rozpoczęciem kolejnego etapu ani potwierdzeniem napraw.

## Pierwsza aktualizacja — realizacja lokalna (23.11.2026)

Użytkownik zlecił wdrożenie wszystkich oczekujących elementów pierwszej aktualizacji. Zrealizowano lokalnie, do oceny; stan nie został opublikowany.

1. **Opóźnienie śladu rysika.** `StrokePath` ogranicza odległość wygładzonej końcówki od rzeczywistej próbki do około jednego piksela ekranu (limit przeliczany przez zoom). Ograniczenie działa, gdy wskaźnik porusza się w spójnym kierunku; przy drżeniu o naprzemiennym kierunku stabilizacja pozostaje pełna. Test `StrokeLatencyChecks` mierzy 60/120/240 Hz, stabilizację 50/100%, redukcję drżenia i dokładny koniec kreski.
2. **Interfejs.** Płaski pasek narzędzi bez podziału na sekcje, spójne ikony, nowe kolory obu motywów, ikonowy przycisk menu, podpowiedzi skrótów i większe odstępy suwaków. Zintegrowany wybór koloru jest zawsze widoczny w stopce, również w układzie kompaktowym.
3. **Paleta.** 24 kolory, wizualny picker HSV z szybką paletą, podglądem i polem HEX. HEX pozostaje dokładną alternatywą.

Kryterium odbioru pozostaje bez zmian: ocena użytkownika na Surface oraz akceptacja wyglądu. Fizyczna weryfikacja opóźnienia, nacisku i gestów jest nadal otwarta.

## Końcowe przygotowanie Release Candidate — zlecono 08.11.2026

1. Odczytać nazwę i wersję z plików projektu. Aktualny projekt określa Paintly 0.1.1; status Release Candidate nie zmienia numeru wersji.
2. Zbudować Release jako framework dependent, Windows x64. Przygotować zwykły folder, bez ZIP, zakładając zainstalowany wymagany .NET Runtime.
3. Umieścić paczkę w `Releases/<NazwaFolderu>-<Wersja>`. Zgodnie z ostatnim poleceniem użytkownika ta paczka ma folder `Releases/Pixicon-0.1.1`; nazwa aplikacji pozostaje Paintly.
4. Wszystkie pliki aplikacji umieścić w `App`, w tym `App/Paintly.exe`. Bezpośrednio w folderze wersji umieścić `Paintly.lnk`, wskazujący na ten EXE i używający jego ikony. Obok App pozostaje wyłącznie skrót.
5. Po utworzeniu i sprawdzeniu nowej paczki usunąć zbędne pliki tymczasowe, bin/obj, stare foldery wyjściowe i wcześniejsze paczki testowe. Sprawdzić pełne ścieżki oraz brak plików śledzonych przez Git. Zachować źródła, dokumentację, konfigurację, repozytorium i nową paczkę.
6. Po poprawnej kompilacji Release i odpowiednich testach zaktualizować STATUS.md, utworzyć czytelny commit Release Candidate i wykonać zwykły push do origin. Gotowa paczka i wyniki testów pozostają poza Git.
7. Po porządkowaniu potwierdzić istnienie EXE i skrótu, cel, katalog roboczy i ikonę skrótu, architekturę x64 oraz framework dependent w runtimeconfig. Podać dokładny folder i wymagany .NET Runtime.

To zlecenie dotyczy pakowania obecnego stanu. Poprawki pierwszej aktualizacji zapisane wyżej pozostają do osobnego rozpoczęcia.

## Ograniczenia etapu 1

Brak silnika dokumentu, zapisu, edycji, historii, schowka, gestów i nacisku. Widoczna krzywa w ustawieniach to statyczny wzornik UI, a nie wynik przyszłego silnika. Suwaki przechowują stan ustawień bez wpływu na raster. Zoom zmienia rozmiar podglądu, zachowując metadane 1920×1280. Brak testów sprzętowych i wydajnościowych; nie deklarujemy ich wyniku.

Etap 1 zakończono osobno. Po poleceniu kontynuacji zrealizowano etap 2 opisany poniżej.

## Zmiana nazwy i nagłówka — 28.10.2026

Obowiązująca nazwa to Paintly (Paintly.sln, src/Paintly/Paintly.csproj, przestrzeń nazw Paintly). Wspólny nagłówek wykorzystuje natywny obszar przeciągania Avalonia 12, z własnymi przyciskami okna i jawnie oznaczonymi obszarami interaktywnymi. Zachowano systemową ramkę zmiany rozmiaru. Zachowanie pasków przewijania jest oddzielone od MainWindow w Views/Behaviors/ScrollActivity.cs; dotyczy także przewijania wewnątrz listy narzędzi. Historyczny wzorzec UI.png został usunięty z projektu; bieżący wygląd dokumentują zrzuty w [SCREENSHOTS.md](SCREENSHOTS.md).

## Etap 2 — wykonano (28.10.2026)

- Drawing/RasterDocument.cs: niezależne od Avalonia dwa rastry Skia, osobny podgląd pociągnięcia i synchronizacja z wątkiem renderującym. Bitmapa dokumentu jest zmieniana po zatwierdzeniu pociągnięcia, nigdy w wyniku zoomu. Limit 16 777 216 pikseli, zwalnianie zasobów przy wymianie i zamknięciu.
- Tools/IDrawingTool i ClassicBrush: wspólny kontrakt oraz pierwszy prawdziwy pędzel. Antyaliasing, okrągłe zakończenia, ciągła rasteryzacja odcinków, krycie całego śladu.
- Views/DrawingSurface.cs: integracja Skia z renderowaniem Avalonia, przechwytywanie wskaźnika, konwersja DIP na piksele, Escape, bez zmiany offsetu podczas uzyskiwania fokusu. Szachownica renderowana shaderem bez tysięcy kontrolek lub prostokątów UI.
- Services/ImageFileService.cs: walidacja przed dekodowaniem, PNG/JPEG/BMP/WebP na wejściu, PNG na wyjściu. Migawka raz na zapis, kodowanie w tle, zapis przez plik tymczasowy w katalogu docelowym.
- ViewModels/MainViewModel.Document.cs: stan dokumentu, polecenia asynchroniczne, serializacja operacji, niezapisane zmiany, anulowanie i błędy. MainWindow pozostaje adapterem okna; formularze i systemowe pickery są w DocumentDialogs.
- Tests/Paintly.Tests: wykonywalne testy bez dodatkowego frameworka. Obieg PNG dla Full HD i 4K, dekodery, krycie i przezroczystość, poprawność współrzędnych i przypadki błędów zapisu.

Źródło integracji renderowania: https://docs.avaloniaui.net/docs/graphics-animation/custom-rendering . Użyto faktycznie zainstalowanych API Avalonia 12.1.4 oraz SkiaSharp 3.119.4, nie przykładowych starszych wersji pakietów z dokumentacji.

Pozostałe etapy nie są realizowane. Cofanie/ponawianie oraz narzędzia klasyczne są następne (etap 3); stabilizacja artystyczna etap 4; nacisk i gesty etap 5. Brak automatycznej orientacji EXIF i zachowania metadanych/profili. Wyniki testów współrzędnych nie oznaczają fizycznej weryfikacji całej macierzy skalowań Windows.


## Etap 3 — wykonano

Wdrożono wspólny kontrakt ITool i implementacje pędzla, ołówka, gumki, wiadra, pipety, tekstu, figur, krzywej, wielokąta, prostokątnego zaznaczenia, lassa, kadrowania i przesuwania. Narzędzia są w Tools/CanvasTools.cs; silnik edycji i maski w Drawing/RasterDocument.Operations.cs. Wspólny ToolContext zawiera niezmienne ustawienia danej interakcji oraz adaptery operacji dokumentu.

Historia przechowuje niezmienne pełne rastry poprzednich rewizji wraz z wymiarami: 128 MB oraz maksymalnie 100 wpisów undo/redo. Nowa edycja usuwa redo, a identyfikatory rewizji pozostają unikalne w nowych gałęziach. Stan ostatniego zapisu jest porównywany z rewizją przy cofnięciu i ponowieniu. To proste rozwiązanie z ograniczonym RAM; kompresja i kafelkowe delty są możliwą optymalizacją później.

Polecenia dokumentu i edycji są w dwóch częściach ViewModelu. DrawingSurface obsługuje wyłącznie mapowanie wejścia, cykl interakcji i renderowanie; zakończone zaznaczenia nie są anulowane podczas operacji menu. ToolSettingsView jest używany zarówno w panelu bocznym, jak i w oknie kompaktowym.

Schowek używa Bitmap API Avalonia 12 (SetBitmapAsync, TryGetBitmapAsync, FlushAsync) oraz lokalnego kodowania PNG. Obrazy ze schowka są dekodowane i walidowane przed wklejeniem. Źródło API: https://docs.avaloniaui.net/docs/how-to/clipboard-how-to . Wypełnienie wiadrem jest 4-spójne, tolerancja jest maksymalną odległością kanałów RGBA w przedziale 0–255. Obliczenia odbywają się poza blokadą renderowania.

Eksport rozszerzono do JPEG, BMP i WebP. JPEG i BMP są spłaszczane na białym tle. BMP jest zapisywany jako nieskompresowany 24-bitowy DIB; PNG, JPEG i WebP używają dostępnych kodeków SkiaSharp. Testy ponownie odczytują każdy format, w tym BMP o szerokości wymagającej paddingu wiersza.

Testy Stage3Checks obejmują silnik oraz polecenia MVVM, w tym pełne przywrócenie wymiarów przez historię, stan zapisanego dokumentu, limity pamięci, schowek przez adapter testowy, wszystkie rodzaje figur i maskę lassa. Osobno sprawdzono prawdziwy systemowy schowek oraz kadrowanie i cofanie w oknie aplikacji. Pełna lista funkcji, skrótów i ograniczeń jest w README.md. Kolejny etap to 4: pędzle artystyczne, interpolacja i stabilizacja. Nie rozpoczęto etapu 4.


## Etap 3.1 — wykonano

Poprawki przed pędzlami artystycznymi: EraseColor jest metadanymi bieżącego RasterDocument. Nowe dokumenty otrzymują je z wyboru tła; import ustala politykę na podstawie obecności przezroczystych pikseli, bez zgadywania na podstawie białych punktów pod kursorem. Operacje historii zachowują politykę. Wymazywanie do białego tła jest zwykłym kompozytowaniem koloru tła; transparentne używa DstOut. Wycięcie i przesunięcie także przywracają tło.

FloodFill porównuje kanały premultiplikowane oraz alfa i rozszerza spójny obszar o przyległą krawędź antyaliasingu. Dla obszarów przezroczystych kompozytuje wypełnienie pod częściowo kryjącym konturem. Testy obejmują syntetyczny wygładzony pierścień i kontrolę pikseli poza nim na obu rodzajach tła.

Podgląd przesuwania posiada tylko jedną bitmapę wycinka, maskę oraz przesunięcie. Renderowanie pokazuje źródło z odtworzonym tłem i wycinek w nowej pozycji; Commit dopiero zmienia bitmapę i historię, Cancel zwalnia podgląd. TextPainter jest współdzielony przez podgląd kursora i rasteryzację tekstu, zapewniając to samo pozycjonowanie i wygląd. DrawingSurface pokazuje również obrys narzędzi i przyciemnienie odrzucanego obszaru kadrowania. Kadrowanie ma Enter/Zastosuj i Escape/Anuluj.

ToolRail zastępuje długą listę narzędzi. Pędzle są jedną grupą z ostatnio wybranym aktywnym wariantem, figury korzystają z siatki ShapePicker. HoldToolButton otwiera wybór po 550 ms przytrzymania bez uruchamiania zwykłego kliknięcia, a strzałka pozostaje zawsze dostępną alternatywą. Ruch powyżej 8 DIP, puszczenie lub utrata przechwytywania zatrzymują zegar przytrzymania. Menu jest wyrównane do górnej krawędzi przycisku i ma wysokość ograniczoną do okna. ToolCursors buforuje niewielkie lokalne kursory z ikoną i hotspotem krzyżyka.

Nowe testy oraz dotychczasowe testy etapów 2–3 przechodzą. Kontrola okna: wybór elipsy z siatki, tekst pod kursorem bez edycji dokumentu, przyciemniony kadr i zamiana pędzla na ołówek przez menu. Fizyczne długie przytrzymanie palcem nie jest deklarowane jako przetestowane na Surface; obsługa sprzętowa pozostaje w etapie 5. Etap 4 nie został rozpoczęty.

## Kursory i wybór narzędzi — 30.10.2026

CursorArtwork definiuje osobne wektorowe sylwetki i punkty działania kursora. Ołówek używa punktu grafitu, wiadro dolnej części kropli; nie ma dodatkowego krzyżyka ani przesuniętej obok ikony. ToolCursors przekazuje te punkty do natywnych kursorów Avalonia. DrawingSurface dalej przelicza rzeczywiste współrzędne wejścia, bez dodatkowego przesuwania pociągnięć.

ToolRail ma jeden przycisk na grupę: zwykłe kliknięcie aktywuje wybraną pozycję, przytrzymanie otwiera warianty. Osobny przycisk strzałki został usunięty; wypełniony narożnik w prawym dolnym rogu (biały dla aktywnego narzędzia, akcentowy dla pozostałych grup) ma IsHitTestVisible=false i działa w obu szerokościach paska. Fokus klawiatury zostaje przy aktywowanym przycisku; Alt+↓ lub F4 otwiera to samo menu. Alt+F4 zachowuje zamykanie okna.

ShapeCatalog rozszerza dotychczasowe osiem figur o dziewięć nowych: Heart, Star, Diamond, Pentagon, Hexagon, Trapezoid, Lightning, SpeechBubble, Plus. Dotychczasowe indeksy pozostały zachowane. Nowe figury używają jednej geometrii dla ikony i skalowanego rastra. Testy sprawdzają cały katalog, wszystkie nowe figury w obu trybach, podgląd, cofanie i pozycje hotspotów. Kontrola Windows: brak osobnych strzałek, siatka figur, wybór i rysowanie serca. Etap 4 nadal nierozpoczęty.

## Kompaktowy układ, okna i zatwierdzanie — 30.10.2026

Usunięto IsEnabled zależne od IsBusy na korzeniu głównego okna. Przejściowa edycja narzędzia ustawia blokadę modelu bez rozgłaszania stanu powodującego przygaszanie wszystkich kontrolek. Polecenia nadal sprawdzają rzeczywisty stan blokady; po operacji historia i dostępność poleceń są odświeżane. InteractionChecks testuje, że równoczesna edycja nie jest wykonywana i że zatwierdzenie pociągnięcia nie publikuje globalnego stanu przygaszenia.

DrawingSurface używa StandardCursorType.None dla Tekstu, zachowując sam raster podglądu treści. ToolRail ma przyciski 44×44 w trybie kompaktowym. MainWindow przechowuje opcjonalny ręczny wybór zwinięcia paska, niezależny od automatycznej adaptacji. Stopka ma jeden rząd o stałej wysokości 48 DIP i paletę przewijaną poziomo.

ChromeDialog zapewnia wspólną belkę własnym oknom aplikacji, w tym ustawieniom małego układu. Logo w nagłówkach to assets/images/logo.png z nowego zestawu ikon Paintly, bez generowania nowej grafiki. Sprawdzono wygląd okna ustawień, kompaktowego paska i stopki oraz rysowanie w małym oknie. Projekt kompiluje się w Release, a zestaw testów obejmuje nową regresję zatwierdzania.

## Etap 4 — implementacja lokalna, do akceptacji (30.10.2026)

BrushCatalog jest wspólnym katalogiem dziewięciu wariantów rysowania. StrokePath próbkuje drogę co 1 px, stabilizuje pozycję filtrem zależnym od przebytej odległości i rozkłada odciski równomiernie. Dzięki temu podział tego samego odcinka na więcej zdarzeń nie zwiększa krycia. Stabilizacja jest regulowana od 0 do 100%, a końcowy odcinek dochodzi do punktu puszczenia przycisku. Istniejący silnik zachowuje oddzielny podgląd oraz jeden wpis historii na pociągnięcie.

BrushStroke implementuje cienki początek tuszu, eliptyczny marker o kryciu 55% wybranej wartości, cząstki aerografu, faktury kredki i pastelu, radialne transparentne plamy akwareli oraz płaską stalówkę pod kątem −45°. Proceduralny papier 64×64 jest nieruchomy względem dokumentu. Obiekty SKPaint i shader są tworzone raz na pociągnięcie i zwalniane przez RasterDocument. Przemieszczanie nie tworzy pełnych bitmap roboczych. Zegar aerografu 33 ms działa tylko podczas aktywnego przechwycenia wskaźnika i jest zatrzymywany przy puszczeniu, anulowaniu lub odłączeniu widoku.

Panel ustawień udostępnia stabilizację dla całej grupy rysowania i gumki; każdy nowy wariant ma opis oraz kursor z punktem działania na końcówce. Zachowano dotychczasowe przytrzymanie grupy i osobne pozycje gumki/wiadra. Nie zmieniano ogólnego projektu wizualnego.

Stage4Checks obejmuje wszystkie style, niezależność gęstości od próbkowania na tym samym odcinku przy stabilizacji 0 i 75%, redukcję syntetycznego drżenia, subpikselowy koniec, pojedyncze kliknięcie, krycie, zgodność podglądu z zatwierdzeniem, maskę zaznaczenia, cancel, undo/redo z identyczną teksturą, narastanie aerografu i zatrzymanie po zakończeniu. Testy cech materiałów sprawdzają prześwity papieru, transparentny brzeg akwareli, łączenie markera i zależność szerokości stalówki od kierunku.

Polecenie `dotnet run --project tests/Paintly.Tests -c Release -- --brush-report` tworzy porównanie PNG i raport JSON w tests/artifacts (ignorowane przez Git). Pomiar dotyczy wyłącznie CPU rasteryzacji takiej samej drogi na podglądzie dokumentu 1920×1280, rozmiaru 32 px i stabilizacji 50%; mediana pięciu prób po rozgrzaniu. Nie obejmuje utworzenia pędzla, kopiowania obrazu przy zatwierdzeniu, UI ani GPU. Licznik alokacji zarządzanych nie mierzy pamięci natywnej. W przykładowym lokalnym przebiegu uzyskano około 3,5–6 ms dla tuszu, ołówka, pędzla i markera, 7–15 ms dla kredki, pastelu i kaligrafii, 19 ms dla akwareli oraz 27 ms dla aerografu na całe pociągnięcie. To nie jest wynik Surface Go ani obietnica opóźnienia pojedynczej klatki.

Kompilacja Release bez błędów i ostrzeżeń, cały zestaw testów przechodzi. W oknie Windows sprawdzono wybór aerografu i kredki, ustawienie stabilizacji na 85%, ślady i pojedyncze cofnięcie oraz przewinięcie listy do kaligrafii i rysowanie nią. Obejrzano wygenerowany arkusz porównania. Akwarela pozostaje lekkim efektem, bez symulacji wody; nacisk, pochylenie, gesty i testy Surface pozostają poza tym etapem. Etap 5 nie został rozpoczęty. Zmiany etapu 4 pozostają lokalne do akceptacji i polecenia kontynuacji.

### Poprawki aerografu i pióra — 02.11.2026

Aerograf łączy radialną mgiełkę o miękkim spadku krycia z rzadszymi drobinami. Zastępuje to wcześniejszy bardzo słaby, punktowy rozprysk; krycie całego śladu nadal jest stosowane raz, a przytrzymanie zagęszcza pigment w jego granicach. Pędzel tuszowy ma teraz kierunkową charakterystykę pióra: cienkie kreski do góry i pełne w dół, z filtrowaniem szerokości względem drogi. Zachowano delikatny początek, brak zależności od częstości zdarzeń i wspólną historię. Algorytm nie udaje sprzętowego nacisku.

BrushRefinementChecks sprawdza widoczny korpus i różnicę krycia 20/50/100% przy rozmiarach 8, 24, 80 i 150 px, miękki brzeg, widoczność przy zoomie 35%, różnicę grubości kreski pióra w obu kierunkach, zgodność przy gęstym i rzadkim wejściu oraz ciągłość po zawróceniu. Opcja --brush-report generuje dodatkowy arkusz stage4-airbrush-ink.png. Obejrzano rzeczywiste rastry porównawcze. Dotychczasowy pomiar czasu powyżej opisuje pierwotną wersję etapu 4; aktualne pomiary można odtworzyć tym samym poleceniem.

## Etap 5 — implementacja lokalna i testy automatyczne (02.11.2026)

Przed rozpoczęciem zapisano zaakceptowany etap 4 na GitHub: 436e892. Etap 5 pozostaje lokalny do oceny. Fizyczne próby Surface Go 2 i rysika wymagają urządzenia; lista oczekiwanych zachowań i niepotwierdzonych wyników jest w SURFACE-TESTS.md. Etap 6 nie został rozpoczęty.

Zweryfikowano API faktycznie zainstalowanej Avalonia 12.1.4 i źródła tej wersji: PointerType, PointerPointProperties.Pressure, IsEraser/IsInverted, ContactRect, GetIntermediatePoints i PreventGestureRecognition. Nacisk jest próbkowany z pozycją i interpolowany w StrokePath, a BrushStroke skaluje końcówkę wszystkich wariantów. ToolContext przenosi bieżący nacisk; opcja UsePenPressure jest niezmienna przez daną interakcję. Mysz i palec korzystają z pełnego rozmiaru, brak dodatniego skończonego nacisku zachowuje wcześniejszą bezpieczną wartość. API nie rozróżnia pewnie stałego nacisku sterownika od prawidłowej próbki 0,5, dlatego istnieje jawny przełącznik wyłączenia nacisku. Pochylenie i obrót rysika nie są interpretowane. Gumka odwróconego rysika działa tymczasowo, z odpowiednim kursorem i polityką tła dokumentu.

CanvasViewport jest adapterem wejścia nad istniejącym ScrollViewer. Śledzi identyfikatory kontaktów dotyku, przejmuje nawigację przed narzędziami i wyłącza dla tych kontaktów wbudowane rozpoznawanie gestów. Rysowanie myszą i rysikiem także blokuje wbudowany gest przewijania, który inaczej mógł przechwycić pociągnięcie pióra. Jednym palcem domyślnie przesuwa się obraz; po włączeniu Rysuj palcem pierwszy kontakt używa narzędzia, a drugi anuluje podgląd i przechodzi do nawigacji. Wiadro, pipeta i tekst dotykowe wykonują akcję dopiero po puszczeniu, aby gest nie zostawiał natychmiastowej edycji. Po odjęciu jednego palca nawigacja trwa do zakończenia wszystkich kontaktów. Punkt dokumentu pod środkiem gestu jest kotwicą zoomu; uwzględnia się faktyczne położenie wycentrowanego płótna, padding i offset przewijania, z granicami 10–150%. Zmiana widoku nie tworzy historii.

PointerPolicy ogranicza przypadkowy dotyk: pierwszeństwo aktywnego rysika, 600 ms ochrony od ostatniego sygnału oraz opcjonalny próg dużego kontaktu 36 DIP. ContactRect może nie być dostępny z danego sterownika; nie deklarujemy sprzętowego palm rejection. Utrata aktywności okna, przechwycenia, odłączenie widoku, Escape i zmiana ustawień anulują interakcję i zatrzymują aerograf. Początek kolejnego kontaktu rysika zachowuje oczekujące punkty krzywej/wielokąta. Istniejący responsywny układ udostępnia ustawienia zarówno w panelu, jak i własnym oknie kompaktowym.

Dodano Stage5Checks (nacisk, materiały, historia, polityka i geometria) oraz Stage5UiChecks na Avalonia.Headless 12.1.4, dostępnej wyłącznie w projekcie testów. Testy uruchamiają rzeczywiste kontrolki, dotyk z wieloma identyfikatorami, trasowane zdarzenia rysika i pełne MainWindow. Sprawdzają pan, kotwicę pinch, brak zmian obrazu, przejście z rysowania do gestu, bezpieczne wiadro, priorytet rysika, gumkę, wielokąt, pion/poziom i symulowane skalowanie 150%. To testy zdarzeń i układu, bez fizycznego digitizera. Cały zestaw przechodzi, a kompilacja Release ma 0 błędów i ostrzeżeń. W zwykłym oknie Windows sprawdzono ustawienia, rysowanie myszą i cofanie, zmniejszenie okna oraz osobny panel ustawień.

Źródła pierwotne:
- [Urządzenia wskaźnikowe](https://docs.avaloniaui.net/docs/input-interaction/pointer)
- [Własne rozpoznawanie gestów i filtrowanie urządzeń](https://docs.avaloniaui.net/docs/input-interaction/gestures)
- [Właściwości wskaźnika, wersja 12.1.4](https://github.com/AvaloniaUI/Avalonia/blob/12.1.4/src/Avalonia.Base/Input/PointerPoint.cs)
- [Próbki pośrednie i blokowanie gestów, wersja 12.1.4](https://github.com/AvaloniaUI/Avalonia/blob/12.1.4/src/Avalonia.Base/Input/PointerEventArgs.cs)
- [Headless: wielodotyk i symulacja DPI](https://github.com/AvaloniaUI/Avalonia/blob/12.1.4/src/Headless/Avalonia.Headless/HeadlessWindowExtensions.cs)

## Etap 6 — lokalna paczka do oceny (02.11.2026)

Użytkownik zaakceptował implementację etapu 5 i odłożył próby nacisku na koniec; przed rozpoczęciem etapu 6 zapisano 28852af na GitHub. Nowe zmiany pozostają lokalne. Wykonano pomiary FHD i 4K, optymalizację wiadra, skanu alfa importu i zapisu BMP, regresje formatów pikseli/paddingu/premultiplikacji, kontrolę historii oraz anulowania zasobów. W pojedynczym lokalnym pomiarze całego wypełnienia 4K czas spadł z 6443 do 174 ms. To wynik diagnostyczny tego komputera, nie Surface.

Ujednolicono motywy i stany przycisków, dodano IconButton do operacji obrazu i okien, zmniejszono suwaki ustawień, zachowując przyciski kompaktowe i stopkę. Usunięto oznaczenie etapu z produktu, dodano Cały obraz / Ctrl+0 i walidowany wybór koloru HEX. Testy Headless obejmują oba motywy, pion/poziom i 100/125/150/200% DPI; działają w osobnym procesie, aby uniknąć zależności od wątku kontynuacji testów konsolowych.

WindowsPortable publikuje win-x64 z własnym .NET i bez przycinania. Publish-Windows.ps1 domyślnie uruchamia Release i testy, pakuje pełny folder, dodaje instrukcję/licencje oraz tworzy ZIP, SHA-256 i manifest z informacją o lokalnych zmianach. Artefakty są ignorowane przez Git. Uruchomiono program z rozpakowanego ZIP-a; proces ładował runtime i Skia z własnego katalogu. W zwykłym oknie sprawdzono rysowanie, cofanie, fit, HEX i motywy.

Pełny zakres, wyniki, pamięć oraz ograniczenia zapisano w RELEASE-CHECKS.md. Etap 6 jest gotowy lokalnie do oceny. Pozostają próby fizycznego Surface odłożone przez użytkownika; nie wykonano publicznego wydania ani zapisu etapu 6 na GitHub. Dalsze poprawki lub wysłanie zależą od polecenia użytkownika.
