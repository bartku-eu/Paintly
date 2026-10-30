# Paintly — zasady pracy

## Realizacja projektu

- Zachowuj podział na etapy opisany w docs/PLAN.md. Nie rozpoczynaj kolejnego etapu bez polecenia użytkownika.
- Stan funkcji i następny etap są zapisane w docs/STATUS.md.
- Dopracowanie wizualne pozostaje na końcową fazę projektu, chyba że użytkownik wcześniej zleci konkretną poprawkę.

## Aktualizowanie GitHub — ustalenie z użytkownikiem

- Pracuj lokalnie podczas implementacji i poprawek danego etapu.
- Gdy użytkownik zaakceptuje dany etap i poprosi o przejście do następnego, najpierw zapisz zaakceptowany stan w GitHub, a dopiero potem rozpocznij następny etap.
- Przed publikacją uruchom kompilację Release i odpowiednie testy, zaktualizuj docs/STATUS.md, utwórz czytelny commit i wykonaj zwykły push do origin.
- Samo zakończenie implementacji przez asystenta nie oznacza akceptacji użytkownika i nie jest poleceniem wysłania zmian.
- Osobna wyraźna prośba użytkownika o zapis lub wysłanie aktualnego stanu na GitHub także upoważnia do publikacji.
- Nie używaj force-push. Nie wysyłaj sekretów, wyników kompilacji, plików tymczasowych ani lokalnych artefaktów testowych.
- Po wysłaniu zmian podaj link do repozytorium lub commitu oraz krótko potwierdź wynik.

## Weryfikacja

```powershell
dotnet build Paintly.sln -c Release
dotnet run --project tests/Paintly.Checks -c Release
```
