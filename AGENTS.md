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

## Pakowanie po etapie lub RC

Po każdym ukończonym etapie gotowym do testów oraz po każdym Release/RC przygotuj lokalną paczkę Windows:

1. Odczytaj `Product` i `Version` z `src/Paintly/Paintly.csproj`.
2. Zbuduj Release i uruchom `Paintly.Checks`, następnie opublikuj framework dependent dla `win-x64` (`-p:PublishProfile=WindowsPortable`, bez ZIP i bez dołączania runtime).
3. Zapisz paczkę w `Releases/<Product>-<Version>/`: podfolder `App` z plikami aplikacji oraz skrót `<Product>.lnk` bezpośrednio obok, wskazujący `App/<AssemblyName>.exe` i jego ikonę.
4. Dodaj `START.txt`, `THIRD-PARTY-NOTICES.txt` i `licenses` zgodnie z `packaging/`.
5. Sprawdź EXE x64, `runtimeconfig.json` (Microsoft.NETCore.App, bez `includedFrameworks`), brak `coreclr.dll`/`hostfxr.dll`/`hostpolicy.dll`, cel skrótu i brak nieoczekiwanych plików obok `App`.
6. Usuń `bin`, `obj`, `tests/artifacts`, core dumpy i stare pliki tymczasowe. Nie usuwaj nowej paczki; stare paczki usuwaj tylko po poleceniu użytkownika.
7. Nie zmieniaj kodu, nie twórz commitów i nie publikuj na GitHubie w ramach samego pakowania. Podaj dokładną ścieżkę paczki i wymagany .NET Runtime.

Na Windows służy do tego `scripts/Publish-Windows.ps1`. Na Linux tworzenie `.lnk` wymaga obejścia (brak COM `WScript.Shell`); skrót musi mieć poprawny cel, katalog roboczy i ikonę.

## Weryfikacja

```powershell
dotnet build Paintly.sln -c Release
dotnet run --project tests/Paintly.Checks -c Release
```
