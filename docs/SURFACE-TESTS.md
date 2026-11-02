# Próba etapu 5 na Surface

Status: do wykonania na fizycznym urządzeniu. Testy automatyczne i kontrola myszą przeszły; poniższe punkty nie są jeszcze potwierdzone.

Uruchom src/Paintly/bin/Release/net10.0/Paintly.exe wraz z pozostałymi plikami katalogu wynikowego. Utwórz obraz z białym tłem. Ustaw pędzel 24–40 px i krycie 100%. Sekcja Dotyk i rysik jest w ustawieniach narzędzia, również pod przyciskiem w stopce małego okna.

| Próba | Oczekiwany wynik | Wynik sprzętowy |
|---|---|---|
| Rysik: lekko, mocniej, ponownie lekko | Ciągła kreska zmienia grubość. Brak dużej kropki przy podniesieniu pióra. | Do sprawdzenia |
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
