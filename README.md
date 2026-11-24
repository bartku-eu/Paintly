# Paintly

Natywna aplikacja C# / .NET 10 / Avalonia 12.1.4 / SkiaSharp 3.119.4. Ostatni opublikowany kandydat do wydania to Paintly 0.1.1, obejmujący etap 6 i poprawki szybkich kresek rysika. Pierwsza aktualizacja — ograniczenie opóźnienia śladu rysika, odświeżenie interfejsu oraz paleta z wizualnym wyborem koloru — została wdrożona jako Paintly 0.1.2. Opis i zrzuty ekranu opublikowano w repozytorium 24.11.2026; paczka testowa pozostaje lokalna. Stan czeka na ocenę użytkownika. Próby sprzętowe pozostają do potwierdzenia przez użytkownika.

## Uruchomienie

```powershell
dotnet run --project src/Paintly/Paintly.csproj
```

Rozwiązanie: `Paintly.sln`. Kompilacja: `dotnet build Paintly.sln -c Release`.
Gotowa aplikacja: `src/Paintly/bin/Release/net10.0/Paintly.exe`. Wymaga .NET 10 i całego katalogu wynikowego.

## Zrzuty ekranu

![Główne okno Paintly w ciemnym motywie](docs/screenshots/main-dark.png)

Motyw jasny, układ kompaktowy, ustawienia, wybór koloru i panel pędzli: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

## Paczka Windows — Release Candidate

Najnowsza lokalna paczka testowa to `Releases/Paintly-0.1.2` (pierwsza aktualizacja). Poprzednia opublikowana paczka to `Releases/Pixicon-0.1.1`; nazwa folderu Pixicon wynika z wcześniejszego polecenia użytkownika, a aplikacja nadal nazywa się Paintly. Folder wersji zawiera wyłącznie `App` i `Paintly.lnk`. Uruchom skrót lub `App/Paintly.exe`. Zachowaj wszystkie pliki w `App`.

Paczka jest framework dependent, Release, win-x64. Wymaga zainstalowanego **.NET Runtime 10.0 x64** (`Microsoft.NETCore.App`, minimum 10.0.0 lub zgodna aktualizacja 10.0.x). Do uruchomienia wystarczy runtime; SDK służy do budowania. Program działa offline.

Przygotowanie paczki: `powershell -NoProfile -File scripts/Publish-Windows.ps1`. Skrypt odczytuje nazwę i wersję z projektu, buduje Release, uruchamia testy, publikuje do `Releases/<PackageName>-<Version>/App`, dodaje instrukcję i licencje oraz tworzy i sprawdza skrót obok `App`. Bez parametru PackageName używa nazwy aplikacji. Istniejący folder wersji nie jest nadpisywany. Opcja `-SkipChecks` służy do pakowania po osobno zakończonych testach. Skrypt nie usuwa starszych paczek ani wyników kompilacji; końcowe porządkowanie wykonuje się osobno po sprawdzeniu nowej paczki.

Wyniki publikacji w `Releases` są lokalne i ignorowane przez Git. Repozytorium zawiera kod, dokumentację i sposób odtworzenia paczki. Skrót wskazuje na lokalną ścieżkę; po przeniesieniu folderu można uruchomić EXE z `App` lub utworzyć skrót ponownie. Szczegóły pomiarów i weryfikacji: [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md).

## Narzędzia

- Pędzel klasyczny, ołówek (1–8 px), gumka przywracająca tło dokumentu (białe lub przezroczyste), pipeta i wiadro z tolerancją 0–255.
- Tusz, półprzezroczysty marker, aerograf, kredka, pastel, uproszczona akwarela i kaligrafia. Każdy wariant ma własny ślad, kolor, rozmiar i krycie. Aerograf zagęszcza kolor również podczas nieruchomego przytrzymania.
- Tusz naśladuje pióro: cieniej w górę, pełniej w dół, z płynną zmianą grubości. Aerograf daje miękką mgiełkę z rozpryskiem; krycie reguluje jej intensywność także przy oddaleniu płótna.
- Stabilizacja 0–100% dla pędzli, ołówka i gumki. Wyższa wartość łagodzi drobne drżenie, ale ślad nie oddala się od końcówki o więcej niż około jeden piksel ekranu; limit uwzględnia zoom i nie ogranicza wygładzania drgań o zmiennym kierunku. Po puszczeniu ślad dochodzi do rzeczywistej końcówki. Przy 0% nie działa filtr wygładzający.
- Dolna paleta oferuje 24 kolory. Przycisk z gradientem na końcu palety (oraz przycisk **Wybierz kolor…** w ustawieniach) otwiera wizualny wybór dowolnego koloru: pole nasycenia i jasności, pasek odcienia, szybką paletę, podgląd i pole HEX. HEX pozostaje dokładną alternatywą; niepełna wartość zachowuje ostatni prawidłowy kolor.
- Przytrzymanie grupy pędzli otwiera panel 3×3 z półprzezroczystym tłem, cieniem i podświetleniem aktywnego wariantu. Menu aplikacji ma spójny styl, ikony i podpowiedzi skrótów.
- Przycisk **Cały obraz** i Ctrl+0 dopasowują płótno do okna.
- Tekst: treść wielowierszowa, rodzina i rozmiar czcionki, pogrubienie, kursywa, kolor i krycie. Kliknięcie płótna wyznacza początek linii bazowej tekstu. Tekst jest rasteryzowany; zmiany cofa się przez Cofnij.
- Figury: linia, krzywa kwadratowa, prostokąt, zaokrąglony prostokąt, elipsa, trójkąt, strzałka, wielokąt, serce, gwiazda, romb, pięciokąt, sześciokąt, trapez, błyskawica, dymek i krzyżyk. Kontur korzysta z koloru, grubości i krycia narzędzia. Opcjonalne wypełnienie używa tego samego koloru.
- Zaznaczanie prostokątne lub swobodne (lasso), przesuwanie, usuwanie pikseli oraz kadrowanie zaznaczenia. Zaznaczenie ogranicza rysowanie, tekst, gumkę i wiadro. Jest zachowywane przy zmianie narzędzia.
- Kopiuj, wytnij i wklej przez systemowy schowek obrazów. Bez zaznaczenia kopiowany/wycinany jest cały obraz. Wklejanie umieszcza raster w lewym górnym rogu zaznaczenia lub płótna. Większy obraz jest przycinany do płótna.
- Zmiana rozmiaru z interpolacją i opcjonalnym zachowaniem proporcji; obroty o 90° w obie strony i 180°, odbicia poziome i pionowe.
- Cofnij i Ponów obejmują rysowanie, edycję, schowek i zmianę wymiarów. Historia ma limit 128 MB i 100 wpisów łącznie. Najstarsze wpisy są usuwane po przekroczeniu budżetu. Cofnięcie do ostatnio zapisanej rewizji przywraca stan bez niezapisanych zmian.

## Jak rysować figury i zaznaczenia

Wybierz narzędzie po lewej i ustawienia po prawej. Pędzle zajmują jedną wspólną pozycję, pokazującą ostatnio wybrany wariant. Krótkie kliknięcie tej pozycji włącza narzędzie; przytrzymanie przez około 550 ms otwiera grupę rysowania. Mała strzałka w rogu jest wyłącznie oznaczeniem grupy, bez osobnego przycisku. Figury mają analogiczny wybór przez siatkę ikon, również dostępną w panelu ustawień. Wszystkie dziewięć wariantów rysowania jest aktywnych; listę można przewinąć do kaligrafii. Na małym oknie użyj przycisku Ustawienia.

- Standardowa figura: przeciągnij między narożnikami i puść przycisk.
- Krzywa: przeciągnij między końcami, następnie kliknij/przeciągnij punkt wygięcia i puść przycisk.
- Wielokąt: klikaj kolejne wierzchołki; Enter lub dwuklik zatwierdza. Escape anuluje podgląd.
- Zaznaczenie: przeciągnij prostokąt albo zaznacz opcję lassa i obrysuj obszar.
- Przesuwanie: wybierz Przesuwanie, potem przeciągnij wnętrze zaznaczenia. Podczas przeciągania widać rzeczywiste przesuwane piksele i zwalniane tło. Puszczenie zatwierdza całość jako jedną operację historii; Escape przywraca źródło.
- Kadrowanie: wskaż obszar; część odrzucana jest przyciemniana. Enter lub Zastosuj kadrowanie zatwierdza, Anuluj/Escape usuwa podgląd bez edycji. Lasso zachowuje przezroczystość poza maską wewnątrz prostokątnych granic wycinka.
- Escape anuluje bieżącą interakcję lub usuwa zaznaczenie. Otwieranie, zapis i operacje menu anulują niezakończone podglądy figur.

## Pliki i skróty

Nowe obrazy: dowolne wymiary w limicie, białe lub przezroczyste tło. Zoom 10–150% i przewijanie nie zmieniają rozdzielczości dokumentu. Szachownica jest tylko podglądem przezroczystości.

Otwieranie i zapis PNG, JPEG, BMP i WebP. Wybierz rozszerzenie w oknie Zapisz jako (Menu). PNG/WebP zachowują przezroczystość; JPG i 24-bit BMP nakładają obraz na białe tło. BMP ma własny prosty zapis 24-bit, pozostałe formaty używają kodeków Skia. Zapisywanie odbywa się przez plik tymczasowy, z zastąpieniem docelowego pliku dopiero po zakończeniu kodowania. Nieobsługiwane rozszerzenie lub błąd nie czyści oznaczenia niezapisanych zmian.

| Skrót | Operacja |
|---|---|
| Ctrl+N / O / S | Nowy / Otwórz / Zapisz |
| Ctrl+Shift+S | Zapisz jako |
| Ctrl+Z / Y (lub Ctrl+Shift+Z) | Cofnij / Ponów |
| Ctrl+C / X / V | Kopiuj / Wytnij / Wklej |
| Ctrl+A / D | Zaznacz wszystko / Usuń zaznaczenie |
| Ctrl+0 | Dopasuj cały obraz do okna |
| Delete | Usuń piksele zaznaczenia lub całego obrazu |

## Architektura i ograniczenia

Silnik jest niezależny od kontrolek Avalonia. Bieżący ślad ma osobny raster podglądu; zatwierdzenie tworzy wpis historii. Nie ma kopiowania całego obrazu przy każdym ruchu myszy. Dłuższe edycje, kodowanie plików oraz operacje historii wykonują się w tle. Wiadro oblicza wypełnienie na oddzielnej migawce bez długotrwałego blokowania renderowania.

Limit obrazu: 16 777 216 pikseli i 16384 px na bok. Dokument, podgląd, historia i migawki robocze potrzebują dodatkowej pamięci. Przy 4K budżet historii wystarcza na mniej operacji niż przy małym obrazie. Zaznaczenie jest stanem widoku i nie ma osobnej historii; cofane są piksele i wymiary. Wklejanie nie powiększa automatycznie płótna.

Etap 5 dodaje nacisk, dotyk i gesty, zweryfikowane automatycznie na symulowanych wskaźnikach oraz myszą w Windows. Fizyczny Surface i rysik wymagają jeszcze próby opisanej w [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md). Akwarela jest uproszczonym efektem nakładania transparentnych plam, bez symulacji wody. Kaligrafia używa stałego kąta stalówki; tusz łączy charakter kierunkowy z naciskiem, jeżeli dostarcza go rysik. Ustawienia nie są utrwalane. Metadane EXIF i profile kolorów nie są zachowywane, a orientacja EXIF nie jest automatycznie stosowana. Nie ma warstw ani edytora obiektów wektorowych.

## Dotyk i rysik

W ustawieniach jest sekcja **Dotyk i rysik** (na małym oknie otwierana przyciskiem ustawień w stopce):

- **Nacisk rysika zmienia grubość** — domyślnie włączone. Działa na pędzle, ołówek i gumkę. Mysz i palec zachowują stały rozmiar. Brak prawidłowej dodatniej próbki nacisku zachowuje ostatnią bezpieczną wartość; sterownik bez nacisku może dostarczać stałe 0,5. Można wyłączyć nacisk, by zawsze używać wybranego rozmiaru.
- **Rysuj palcem** — domyślnie wyłączone. Jeden palec przesuwa płótno. Po włączeniu palec używa wybranego narzędzia.
- **Dwa palce** — przesuwanie i powiększanie 10–150%, zakotwiczone w punkcie między palcami. Dołożenie drugiego palca anuluje trwający podgląd rysowania. Po podniesieniu jednego palca trwa nawigacja, aż wszystkie palce zostaną podniesione. Gesty nie zmieniają obrazu ani historii. Gdy obraz mieści się w widoku, możliwość przesunięcia ograniczają granice przewijania.
- **Ogranicz przypadkowy dotyk dłoni** — domyślnie włączone. Odrzuca duże kontakty (jeżeli sterownik podaje ich rozmiar) i dotyk przez 600 ms od ostatniego sygnału rysika. W trakcie kontaktu rysika z płótnem dotyk jest zawsze blokowany. To ograniczanie przypadkowych dotknięć, nie gwarancja sprzętowego palm rejection.
- Odwrócony rysik tymczasowo działa jako gumka, jeżeli sterownik zgłasza odwrócenie/końcówkę gumki. Po powrocie końcówki rysującej nadal wybrane jest wcześniejsze narzędzie.

Układ nadal dostosowuje się do szerokości okna: w pionie pasek narzędzi może być kompaktowy, a ustawienia otwierają się osobno. Nacisk nie wpływa na tekst ani figury; pochylenie, obrót i przyciski boczne rysika nie mają specjalnych funkcji.

## Weryfikacja

```powershell
dotnet run --project tests/Paintly.Checks -c Release
```

Testy obejmują silnik, narzędzia i polecenia MVVM: historię i unieważnianie redo, limit pamięci dla 4K, rewizję zapisu i stan niezapisanych zmian, maskę lassa, wycinanie/przesuwanie/kadrowanie/wklejanie, tolerancję wiadra, gumkę, figury, krzywą, wielokąt, tekst, interpolację i obroty. Wszystkie cztery formaty są zapisywane i ponownie dekodowane. Zachowano testy etapu 2 dla Full HD, 4K, krycia, współrzędnych zoom/DPI i błędów zapisu.

Kontrola w oknie Windows: rysowanie, Ctrl+Z/Ctrl+Y, pełne zaznaczenie, kopia do systemowego schowka, usunięcie i wklejenie obrazu, prostokąt, zaznaczenie, kadrowanie i cofnięcie zmiany wymiarów. Po kontroli poprawiono zachowanie zakończonego zaznaczenia przed wykonaniem poleceń.

Pełne testy sprzętowe DPI, Surface Go, dotyku, rysika i pomiary wydajności pozostają na etapach 5–6. Architektura i plan: [docs/PLAN.md](docs/PLAN.md).

Stage5Checks sprawdza nacisk wszystkich wariantów, interpolację jego zmian, bezpieczne wartości zastępcze, politykę dotyku i geometrię gestów. Stage5UiChecks uruchamia rzeczywiste kontrolki w Avalonia.Headless 12.1.4: generuje dotyk jedno- i dwupunktowy oraz zdarzenia rysika, sprawdza kotwicę zoomu, anulowanie śladu, historię, odroczone wiadro, ochronę podczas rysowania, odwróconą gumkę, układ pion/poziom i symulowane DPI. Testy te nie zastępują próby digitizera i sterowników Surface.

Stage6Checks dodaje regresje wypełnienia dla BGRA/RGBA, premultiplikacji, formatu RGB565/Alpha8 i paddingu wierszy, zgodność kompozycji ze Skia, historię, kolor HEX i anulowanie zasobów pędzli. UI sprawdza oba motywy, dopasowanie obrazu i skalowania 100/125/150/200%. Część UI działa w osobnym procesie, aby uniezależnić wątek Avalonia od asynchronicznych testów konsolowych. Pomiar FHD/4K: `dotnet run --project tests/Paintly.Checks -c Release -- --performance` (raport w ignorowanym tests/artifacts).

Etap 4 dodaje testy zgodności krycia, wszystkich śladów, niezależności od częstości zdarzeń, redukcji drżenia, końcówki pociągnięcia, faktur, podglądu, zaznaczeń, cofania i nieruchomego aerografu. Porównanie pędzli i lokalny pomiar rasteryzacji można odtworzyć poleceniem `dotnet run --project tests/Paintly.Checks -c Release -- --brush-report`. Obraz i raport JSON trafiają do ignorowanego `tests/artifacts`. Wynik nie jest pomiarem wydajności Surface Go ani całego interfejsu.

Aplikacja działa lokalnie bez AI, kont, chmury i telemetrii. Przywracanie pakietów podczas budowania wymaga NuGet.

## Etap 3.1 — poprawki wygody

- Gumka, wycinanie i zwalniany obszar przesuwanego zaznaczenia przywracają tło dokumentu. Dla nowego dokumentu rodzaj tła jest zapamiętany niezależnie od koloru bieżących pikseli i zachowany przez operacje historii. Krycie nadal określa siłę gumki. Dla importowanego obrazu obecność kanału z faktyczną przezroczystością oznacza tło przezroczyste; całkowicie nieprzezroczysty obraz otrzymuje białe tło. Standardowe formaty nie zapisują osobno historycznego wyboru tła w Paintly.
- Wiadro porównuje kolory z uwzględnieniem alfa, domyka przylegający piksel antyaliasingu od strony wypełnienia, a na przezroczystości podkłada wypełnienie pod częściowo kryjący kontur. Nie przechodzi swobodnie na drugą stronę granicy.
- Kursor jest samą ikoną narzędzia; końcówka grafitu, pędzla, pipety albo dolna część kropli wiadra jest dokładnym punktem działania; pędzel, ołówek i gumka pokazują też obrys rozmiaru.
- Tekst jest widoczny pod kursorem przed kliknięciem. Podgląd stosuje aktualną czcionkę, kolor, rozmiar i krycie, respektuje zaznaczenie oraz nie zmienia rastra ani historii.
- Przesuwanie pokazuje raster zaznaczenia na żywo, bez kopiowania całego dokumentu przy każdym ruchu. Zatwierdzony wynik odpowiada podglądowi.
- Figury są wybierane przez siatkę ikon. Grupy pędzli i figur otwierają się przytrzymaniem (lub klawiaturą: Alt+↓ / F4 na przycisku); główny przycisk przyjmuje ostatnio wybrany wariant. Gumka, wiadro i pozostałe narzędzia są osobnymi pozycjami. Menu ma ograniczoną wysokość i przewijanie.

Testy `Stage31Checks` obejmują tło gumki i jego zachowanie po undo/resize, wypełnienie wygładzonego konturu na bieli i przezroczystości, brak przejścia wiadra poza kontur, niemodyfikujący podgląd przesuwania, zgodność podglądu z zatwierdzeniem i wspólną rasteryzację tekstu. W oknie sprawdzono siatkę i wybór figur, podgląd tekstu, przyciemnienie kadru, kursory oraz zamianę głównego pędzla na ołówek przez menu. Fizyczne gesty dotykowe i rysik Surface nadal wymagają testów sprzętowych etapu 5.

## Aktualizacja 30.10.2026

Kursory bez dodatkowego krzyżyka mają zdefiniowane punkty działania na widocznych końcówkach ikon. Przycisk pędzla lub figury jest jednym obszarem: krótkie kliknięcie aktywuje narzędzie, przytrzymanie otwiera wybór. Mały trójkąt w dolnym prawym rogu to nieaktywny wskaźnik wielowariantowości. Dla klawiatury dostępne są Alt+↓ i F4 po ustawieniu fokusu na przycisku.

Dodano dziewięć figur: serce, gwiazdę, romb, pięciokąt, sześciokąt, trapez, błyskawicę, dymek i krzyżyk. Wszystkie obsługują kontur, wypełnienie, krycie, podgląd i historię. Katalog ShapeCatalog jest wspólnym źródłem nazw, ikon oraz geometrii nowych figur.

Testy CursorAndShapeChecks sprawdzają położenie punktów działania na grafice kursora, zgodność katalogu, podgląd bez zmiany obrazu, kontur i wypełnienie, odwrotne przeciąganie i cofanie nowych figur. W oknie sprawdzono wybór i rysowanie serca oraz brak osobnych przycisków strzałek. Fizyczne przytrzymanie palcem nadal wymaga testu sprzętowego.

## Układ i płynność — 30.10.2026

Przy narzędziu Tekst systemowy kursor nad płótnem jest ukryty; widoczna pozostaje wyłącznie treść w podglądzie. Pozostałe narzędzia zachowują kursory z punktami działania na końcówkach ikon.

Zatwierdzanie pociągnięcia nadal blokuje równoczesną edycję modelu, lecz nie wyłącza całego drzewa kontrolek ani nie publikuje krótkiego globalnego stanu przygaszenia. Usuwa to mechanizm powodujący widoczne mignięcie po puszczeniu przycisku. Test InteractionChecks sprawdza jednocześnie blokadę drugiej edycji i brak globalnego powiadomienia o przygaszeniu.

Kompaktowy pasek ma przyciski 44×44 DIP. Przycisk nad narzędziami pozwala ręcznie zwijać i rozwijać pasek; bez ręcznej decyzji układ nadal dopasowuje się do szerokości okna. Dolna belka zajmuje 48 DIP i zawiera kolory, ustawienia, wymiary i zoom w jednym rzędzie. Paleta przewija się poziomo zamiast zwiększać wysokość stopki. Status operacji jest dostępny jako podpowiedź dolnej belki.

Nagłówek korzysta z oryginalnego logo palety i pędzla: PNG został bez zmian wyodrębniony z paintly.ico do Assets/logo.png. Własne okna ustawień, nowego dokumentu, skalowania i komunikatów używają wspólnego ChromeDialog z dopasowaną belką, logo i czerwoną ikoną zamknięcia. Systemowe okna wyboru plików zachowują wygląd Windows.

Kontrola okna obejmowała ręczne zwijanie narzędzi, zmniejszenie głównego okna, podgląd samego tekstu, otwarcie ustawień w osobnym oknie, wygląd logo i stopki oraz rysowanie i cofanie w kompaktowym układzie.

## Repozytorium i akceptacja etapów

Prywatne repozytorium: [baciany/Paintly](https://github.com/baciany/Paintly).

Zmiany podczas realizacji etapu powstają lokalnie. Po akceptacji etapu przez użytkownika i poleceniu przejścia do następnego zapisujemy zaakceptowany stan w GitHub przed rozpoczęciem kolejnego etapu. Reguła obowiązuje również przyszłe sesje pracy i jest zapisana w AGENTS.md. Aktualny stan: [docs/STATUS.md](docs/STATUS.md).
