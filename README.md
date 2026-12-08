# prompt-lint

Lokalne narzędzie .NET 10 sprawdzające rekurencyjnie pliki `AGENTS.md`,
`CLAUDE.md` oraz `.github/copilot-instructions.md` w podanym katalogu.
Nazwy plików są dopasowywane dokładnie, z uwzględnieniem wielkości liter.
Skanowanie obejmuje także ukryte katalogi, ale pomija dowiązania symboliczne.

Projekt powstał w ramach serii
[OpenAI Codex - CLI, IDE i chmura w praktyce](https://www.plukasiewicz.net/Codex/Introduction)
(wpisy [11](https://www.plukasiewicz.net/Codex/ProjectBuild)
i [12](https://www.plukasiewicz.net/Codex/ProjectFinale)). Kod w artykułach
to uproszczona wersja referencyjna; to repozytorium zawiera pełną wersję
z ćwiczenia, więc nazwy klas, komunikaty i liczba testów różnią się od wpisów.

## Uruchomienie

```powershell
dotnet run --no-restore --project src/PromptLint -- .
dotnet run --no-restore --project src/PromptLint -- . --max-bytes 65536
dotnet run --no-restore --project src/PromptLint -- --help
```

Argumenty są parsowane ręcznie. Narzędzie nie odczytuje pliku konfiguracyjnego
i nie używa zewnętrznych bibliotek.

## Reguły

| ID | Warunek zgłoszenia |
| --- | --- |
| PL001 | Rozmiar pliku w bajtach przekracza limit, domyślnie 32768 (32 KiB). Równość jest dozwolona. |
| PL002 | Nagłówek Markdown nie ma treści ani podsekcji. Obsługiwane są nagłówki ATX i Setext; nagłówki w blokach kodu są pomijane. |
| PL003 | Lokalna ścieżka w backtickach lub cel linku Markdown nie istnieje. |
| PL004 | Różne pliki wymieniają różne frameworki spośród xUnit, NUnit, MSTest i TUnit. |

PL003 rozwiązuje ścieżki względem katalogu pliku instrukcji. Akceptuje pliki
i katalogi. W backtickach sprawdza fragmenty zawierające separator katalogu
lub rozszerzenie; pomija fragmenty ze spacjami (np. polecenia), zwykłe
identyfikatory, URL-e i globy. W linkach obsługuje cele ze spacjami otoczone
`<…>`, kodowanie procentowe, kotwice i odwołania do definicji linków.
Same kotwice oraz przykłady w blokach kodu nie są sprawdzane.
Skaner obsługuje te konstrukcje w pojedynczych liniach, a nie pełną składnię CommonMark.
Same nazwy opcjonalnych plików instrukcji w backtickach (`AGENTS.md`,
`CLAUDE.md`, `.github/copilot-instructions.md`) są pomijane. Jawne linki
Markdown do tych plików nadal muszą prowadzić do istniejącego celu.

PL004 rozpoznaje nazwy bez względu na wielkość liter, jako osobne słowa,
również w przykładach kodu. Nie interpretuje negacji: „nie używaj NUnit”
także jest wzmianką o NUnit. Kilka frameworków tylko w jednym pliku nie
powoduje konfliktu. Każde zgłoszenie wskazuje plik zawierający inny framework.

## Wyjście i kody zakończenia

Diagnostyki trafiają na standardowe wyjście, uporządkowane według ścieżki,
numeru linii i ID. Numery linii zaczynają się od 1; PL001 wskazuje linię 1.

```text
plik:linia: błąd ID komunikat
```

- `0`: brak błędów, także gdy nie znaleziono plików instrukcji, lub wyświetlenie pomocy.
- `1`: co najmniej jedno zgłoszenie PL001–PL004.
- `2`: błędne argumenty lub błąd dostępu/odczytu. Komunikat trafia na standardowe wyjście błędów.

## Budowanie, testowanie i lokalny pakiet

Pakiety przywracane są oddzielnie przez użytkownika.

```powershell
dotnet build --no-restore
dotnet test --no-restore
dotnet pack src/PromptLint/PromptLint.csproj --no-restore --configuration Debug --output artifacts
dotnet tool install --tool-path .tools --add-source artifacts PromptLint
.tools/prompt-lint .
```

Testy używają istniejącego projektu xUnit i tworzą dane wyłącznie w katalogu
tymczasowym. Instalacja narzędzia jest opcjonalna; polecenia powyżej nie
publikują pakietu.

## CI i samokontrola

GitHub Actions uruchamia restore, build, testy, samokontrolę instrukcji
i pakowanie narzędzia przy pull requestach oraz pushach na main.
Restore w CI jest osobnym krokiem; lokalnie pakiety nadal przywraca użytkownik.

Po zbudowaniu projektu samokontrolę można uruchomić w PowerShellu:

```powershell
./.github/scripts/Test-SelfLint.ps1
```

Skrypt kopiuje śledzone pliki do katalogu tymczasowego, zachowując ich układ,
ale pomija celowo błędny folder demo. Nowe pliki uwzględnia po `git add`.
Oryginalne pliki pozostają na miejscu. Bezpośrednie sprawdzenie całego
repozytorium poleceniem `dotnet run --no-restore --project src/PromptLint -- .`
zgłosi także błędy z demo - jest to oczekiwane zachowanie.

## Licencja

[MIT](LICENSE)
