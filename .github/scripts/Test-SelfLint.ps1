$ErrorActionPreference = 'Stop'
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$temporaryRoot = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath())
$snapshot = Join-Path $temporaryRoot ('prompt-lint-self-' + [guid]::NewGuid().ToString('N'))
$tool = Join-Path $repositoryRoot 'src/PromptLint/bin/Debug/net10.0/PromptLint.dll'

if (-not (Test-Path -LiteralPath $tool)) {
    throw 'Najpierw uruchom dotnet build --no-restore.'
}

try {
    New-Item -ItemType Directory -Path $snapshot | Out-Null
    $files = @(git -C $repositoryRoot -c core.quotepath=false ls-files)
    if ($LASTEXITCODE -ne 0) { throw 'Nie udało się odczytać listy śledzonych plików.' }
    foreach ($file in $files) {
        if ($file.StartsWith('demo/', [System.StringComparison]::Ordinal)) { continue }
        $destination = Join-Path $snapshot $file
        New-Item -ItemType Directory -Path ([System.IO.Path]::GetDirectoryName($destination)) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $repositoryRoot $file) -Destination $destination
    }
    if (-not (Test-Path -LiteralPath (Join-Path $snapshot 'AGENTS.md'))) {
        throw 'W śledzonych plikach brakuje AGENTS.md.'
    }
    & dotnet $tool $snapshot
    if ($LASTEXITCODE -ne 0) { throw 'Samokontrola prompt-lint wykryła problemy.' }
    Write-Output 'Samokontrola: brak problemów w instrukcjach projektu.'
}
finally {
    $resolvedSnapshot = [System.IO.Path]::GetFullPath($snapshot)
    $expectedPrefix = Join-Path $temporaryRoot 'prompt-lint-self-'
    if (-not $resolvedSnapshot.StartsWith($expectedPrefix, [System.StringComparison]::Ordinal)) {
        throw 'Nieoczekiwana ścieżka katalogu tymczasowego.'
    }
    if (Test-Path -LiteralPath $resolvedSnapshot) {
        Remove-Item -LiteralPath $resolvedSnapshot -Recurse -Force
    }
}
