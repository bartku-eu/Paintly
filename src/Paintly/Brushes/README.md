# Pędzle

Moduł niezależny od Avalonia. `BrushCatalog` określa dziewięć wariantów, rozmiar końcówki, odstęp próbek i krycie markera. `StrokePath` próbkuje ruch co piksel drogi, filtruje pozycję i interpoluje równomierne odciski końcówki. Gęstość farby i siła stabilizacji nie zależą od liczby zdarzeń wskaźnika. Po zakończeniu krótki ogon dochodzi do punktu puszczenia; pojedyncze kliknięcie zostawia jeden odcisk.

`BrushStroke` utrzymuje farbę, shader i fakturę przez całe pociągnięcie. Kredka i pastel korzystają z proceduralnej faktury 64×64 osadzonej we współrzędnych dokumentu. Akwarela używa radialnych, półprzezroczystych odcisków z delikatnym ciemniejszym brzegiem. Marker i kaligrafia mają eliptyczną, nachyloną końcówkę. Tusz zaczyna się cienko i zmienia szerokość płynnie zależnie od kierunku: ruchy w górę są cienkie, w dół pełniejsze. Aerograf łączy radialną miękką mgiełkę z drobnymi cząstkami; `Pulse()` dodaje porcję przy przytrzymaniu, a zegar 33 ms należy do widoku. Globalne krycie ogranicza cały ślad, także przy nieruchomym zagęszczaniu.

Nie powstaje bitmapa ani nowy SKPaint przy każdym ruchu. Jedynym pełnym rastrem roboczym jest istniejący podgląd RasterDocument. Zasoby pędzla są zwalniane przy zatwierdzeniu, anulowaniu, zmianie dokumentu i zamknięciu. Krycie podglądu ogranicza całe pociągnięcie; lokalna gęstość tekstury i nakładanie osobnych pociągnięć pozostają widoczne.

To lekkie efekty rastrowe, bez symulacji płynu, nacisku ani pochylenia rysika. Obsługa sprzętowa jest zaplanowana w etapie 5.
