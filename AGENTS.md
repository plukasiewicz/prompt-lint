# prompt-lint

Narzędzie wiersza poleceń (.NET 10, `dotnet tool`), które sprawdza pliki instrukcji dla agentów AI:
`AGENTS.md`, `CLAUDE.md` i `.github/copilot-instructions.md`.

## Struktura
- `src/PromptLint` - narzędzie; każda reguła to osobna klasa w `src/PromptLint/Rules`
- `tests/PromptLint.Tests` - testy xUnit

## Build i testy
- Pakiety przywracam sam. Używaj `dotnet build --no-restore` i `dotnet test --no-restore`.
- Zmiana jest gotowa, gdy wszystkie testy przechodzą.

## Konwencje
- Bez zewnętrznych pakietów NuGet w `src/` - tylko biblioteka standardowa .NET.
- Nowa reguła = klasa implementująca `IRule` + identyfikator `PLxxx` + testy (przypadek z błędem i bez błędu).
- Komunikaty dla użytkownika po polsku, kod i nazwy po angielsku.
- Testy tworzą pliki w katalogu tymczasowym, nigdy w repozytorium.

## Czego nie robić
- Nie zmieniaj formatu wyjścia (`plik:linia: poziom ID komunikat`) bez pytania - używa go CI.
- Nie dodawaj pakietów NuGet bez pytania.

## Code Review Rules
- Reguła bez testu dla przypadku poprawnego (brak zgłoszenia) to błąd P1.
- Wyrażenia regularne muszą mieć test na adres URL i wzorzec glob, żeby nie zgłaszały fałszywych błędów.