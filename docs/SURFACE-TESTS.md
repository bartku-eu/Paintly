# Próba etapu 5 na Surface

Status: do wykonania na fizycznym urządzeniu. Testy automatyczne i kontrola myszą przeszły; poniższe punkty nie są jeszcze potwierdzone.

## Uwagi użytkownika i poprawki z 04.11.2026

Użytkownik zgłosił wrażenie pomijania ruchów i nakładanie się ikony narzędzia, fizycznej końcówki i kropki. Test z symulowanym wejściem rysika odtworzył zgubienie kolejnego krótkiego pociągnięcia podczas zapisu poprzedniego. Wersja 0.1.1 kończy zapis kreski przed obsługą następnego kontaktu i chowa ikonę oraz obrys rozmiaru przy rysiku. Testy automatyczne sprawdzają obie kreski oraz powrót ikony po ruchu myszy. Zgodność z zachowaniem konkretnego rysika pozostaje do potwierdzenia na Surface.

## Uwagi użytkownika z 06.11.2026 — do pierwszej aktualizacji

Ślad rysika w Paintly ciągnie się z delikatnym opóźnieniem i nie daje wrażenia płynnego rysowania. W OneNote użytkownik odbiera ślad jako natychmiastowy i przyjemny. Zaplanowano diagnozę oraz poprawę jako pierwszy priorytet aktualizacji. Przyczyna nie jest jeszcze ustalona; wcześniejsza poprawka gubienia szybkich kresek nie potwierdza rozwiązania tego problemu.

Podczas weryfikacji porównać na tym samym urządzeniu szybkie i wolne kreski w Paintly oraz OneNote. W Paintly sprawdzić stabilizację wyłączoną i włączoną oraz różne narzędzia i rozmiary płótna. Zapisać ustawienia i odczuwalny odstęp śladu od końcówki. Odbiór poprawki wymaga oceny użytkownika na urządzeniu.

## Lista prób

Uruchom `Releases/Pixicon-0.1.1/Paintly.lnk` lub `Releases/Pixicon-0.1.1/App/Paintly.exe`. Zachowaj wszystkie pliki w App. Paczka wymaga .NET Runtime 10.0 x64. Utwórz obraz z białym tłem. Ustaw pędzel 24–40 px i krycie 100%. Sekcja Dotyk i rysik jest w ustawieniach narzędzia, również pod przyciskiem w stopce małego okna.

| Próba | Oczekiwany wynik | Wynik sprzętowy |
|---|---|---|
| Rysik: lekko, mocniej, ponownie lekko | Ciągła kreska zmienia grubość. Brak dużej kropki przy podniesieniu pióra. | Do sprawdzenia |
| Szybkie i wolne kreski, porównanie z OneNote | Ślad nadąża za końcówką, bez odczuwalnego opóźnienia i utraty płynności. | Użytkownik zgłosił opóźnienie 06.11.2026; poprawka zaplanowana |
| Kilka krótkich kresek lub kropek rysikiem w szybkim tempie | Każdy kontakt zostawia własny ślad. | Do sprawdzenia |
| Zbliż rysik do płótna, narysuj kreskę i przejdź na mysz | Podczas pracy rysikiem aplikacja chowa ikonę i obrys rozmiaru. Ruch myszy przywraca jej kursor. | Do sprawdzenia |
| Wyłącz nacisk, narysuj tę samą kreskę | Stały wybrany rozmiar niezależnie od siły. | Do sprawdzenia |
| Mysz przy włączonym nacisku | Stały rozmiar, zwykłe rysowanie. | Do sprawdzenia |
| Rysuj palcem wyłączone: przesuń palcem powiększony obraz | Nawigacja bez zmian obrazu i bez nowego Cofnij. | Do sprawdzenia |
| Dwa palce: rozsuń, zsuń i przesuń | Zoom 10–150%; punkt obrazu pozostaje między palcami, dopóki pozwalają granice przewijania. | Do sprawdzenia |
| Rysuj palcem włączone: rysuj, potem dołóż drugi palec | Bieżący ślad znika, zaczyna się nawigacja; po podniesieniu jednego palca rysowanie nie wraca samoczynnie. | Do sprawdzenia |
| Wiadro lub tekst, dołóż drugi palec przed puszczeniem pierwszego | Nawigacja nie powoduje wypełnienia ani wstawienia tekstu. | Do sprawdzenia |
| Oprzyj dłoń podczas pisania rysikiem | Brak dodatkowej kreski i przypadkowej nawigacji. Ochrona zależy od danych dostarczanych przez urządzenie. | Do sprawdzenia |
| Podnieś rysik i odczekaj sekundę, następnie użyj palca | Dotyk ponownie działa zgodnie z ustawieniem Rysuj palcem. | Do sprawdzenia |
| Odwróć rysik, jeśli ma gumkę | Chwilowo wymazuje do tła; po powrocie końcówki wraca wybrane narzędzie. | Do sprawdzenia |
| Obróć urządzenie poziom/pion, otwórz ustawienia | Płótno i ustawienia są dostępne; rozdzielczość obrazu się nie zmienia. | Do sprawdzenia |
| Przełącz aplikację w trakcie śladu lub gestu | Brak zablokowanego narzędzia i samoczynnego rysowania po powrocie. | Do sprawdzenia |

Przy zgłaszaniu problemu podaj narzędzie, ustawienie nacisku/palca, przybliżony zoom oraz model rysika. Nie trzeba zapisywać testowych rysunków.
