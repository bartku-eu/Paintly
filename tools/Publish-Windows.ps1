[CmdletBinding()]
param(
    [switch]$SkipChecks,
    [string]$PackageName,
    [int]$Keep = 3
)

$ErrorActionPreference = 'Stop'
$paintlyRepo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $paintlyRepo
try {
    if ($Keep -lt 1) { throw 'Liczba zachowywanych buildów musi być większa od zera.' }
    if (-not $SkipChecks) {
        & dotnet build Paintly.sln -c Release
        if ($LASTEXITCODE -ne 0) { throw 'Kompilacja nie powiodła się.' }
        & dotnet run --project tests/Paintly.Tests -c Release --no-build
        if ($LASTEXITCODE -ne 0) { throw 'Testy nie przeszły.' }
    }

    $paintlyProject = Join-Path $paintlyRepo 'src/Paintly/Paintly.csproj'
    $paintlyPropertiesJson = & dotnet msbuild $paintlyProject -nologo -getProperty:AssemblyName,Product,Version -p:Configuration=Release
    if ($LASTEXITCODE -ne 0) { throw 'Nie można odczytać metadanych projektu.' }
    $paintlyProperties = ($paintlyPropertiesJson -join "`n" | ConvertFrom-Json).Properties
    $paintlyName = $paintlyProperties.Product
    $paintlyAssembly = $paintlyProperties.AssemblyName
    $paintlyVersion = $paintlyProperties.Version
    if ([string]::IsNullOrWhiteSpace($PackageName)) { $PackageName = $paintlyName }
    foreach ($paintlyPart in @($PackageName, $paintlyName, $paintlyAssembly, $paintlyVersion)) {
        if ([string]::IsNullOrWhiteSpace($paintlyPart) -or $paintlyPart -in @('.', '..') -or
            $paintlyPart.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0 -or
            $paintlyPart.EndsWith('.') -or $paintlyPart.EndsWith(' ')) {
            throw 'Nazwa lub wersja nie nadaje się do użycia w nazwie pliku.'
        }
    }

    $paintlyArtifacts = Join-Path $paintlyRepo 'artifacts'
    New-Item -ItemType Directory -Path $paintlyArtifacts -Force | Out-Null
    $paintlyRelease = Join-Path $paintlyArtifacts "$PackageName-$paintlyVersion"
    if (Test-Path -LiteralPath $paintlyRelease) {
        Write-Output "Zastępowanie istniejącego builda: $paintlyRelease"
        Remove-Item -LiteralPath $paintlyRelease -Recurse -Force
    }
    New-Item -ItemType Directory -Path $paintlyRelease | Out-Null
    & dotnet publish $paintlyProject -c Release -r win-x64 --self-contained false -p:PublishProfile=WindowsPortable -o $paintlyRelease
    if ($LASTEXITCODE -ne 0) {
        if (Test-Path -LiteralPath $paintlyRelease) { Remove-Item -LiteralPath $paintlyRelease -Recurse -Force }
        throw 'Przygotowanie paczki nie powiodło się.'
    }

    Get-ChildItem -LiteralPath $paintlyRelease -Filter '*.pdb' -File -Recurse | Remove-Item -Force

    $paintlyRequired = @("$paintlyAssembly.exe", "$paintlyAssembly.dll", "$paintlyAssembly.deps.json", "$paintlyAssembly.runtimeconfig.json", 'SkiaSharp.dll', 'libSkiaSharp.dll', 'assets/icons/paintly.ico', 'assets/images/logo.png')
    foreach ($paintlyRequiredFile in $paintlyRequired) {
        if (-not (Test-Path -LiteralPath (Join-Path $paintlyRelease $paintlyRequiredFile) -PathType Leaf)) {
            throw "Brakuje pliku: $paintlyRequiredFile"
        }
    }
    if (Test-Path -LiteralPath (Join-Path $paintlyRelease 'App')) {
        throw 'Paczka nie może zawierać dodatkowego folderu App.'
    }
    $paintlyRuntime = (Get-Content -LiteralPath (Join-Path $paintlyRelease "$paintlyAssembly.runtimeconfig.json") -Raw | ConvertFrom-Json).runtimeOptions
    $paintlyFrameworks = @($paintlyRuntime.framework) + @($paintlyRuntime.frameworks)
    $paintlyFramework = $paintlyFrameworks | Where-Object { $_ -and $_.name -eq 'Microsoft.NETCore.App' } | Select-Object -First 1
    if (-not $paintlyFramework -or $paintlyRuntime.includedFrameworks) {
        throw 'Paczka nie ma oczekiwanej zależności od systemowego .NET Runtime.'
    }
    $paintlyBundledRuntime = Get-ChildItem -LiteralPath $paintlyRelease -File -Recurse | Where-Object {
        $_.Name -in @('coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll', 'System.Private.CoreLib.dll')
    }
    if ($paintlyBundledRuntime) { throw 'W paczce znaleziono nieoczekiwane pliki środowiska .NET.' }

    $paintlyExe = Join-Path $paintlyRelease "$paintlyAssembly.exe"
    $paintlyReader = [IO.BinaryReader]::new([IO.File]::OpenRead($paintlyExe))
    try {
        $paintlyReader.BaseStream.Position = 0x3c
        $paintlyReader.BaseStream.Position = $paintlyReader.ReadInt32()
        if ($paintlyReader.ReadUInt32() -ne 0x00004550 -or $paintlyReader.ReadUInt16() -ne 0x8664) {
            throw 'EXE nie jest aplikacją Windows x64.'
        }
    } finally { $paintlyReader.Dispose() }

    $paintlyInstructions = [IO.File]::ReadAllText((Join-Path $paintlyRepo 'tools/packaging/START.txt'))
    $paintlyInstructions = $paintlyInstructions.Replace('{{APP_NAME}}', $paintlyName).Replace('{{VERSION}}', $paintlyVersion).Replace('{{EXE}}', "$paintlyAssembly.exe").Replace('{{RUNTIME_VERSION}}', $paintlyFramework.version)
    [IO.File]::WriteAllText((Join-Path $paintlyRelease 'START.txt'), $paintlyInstructions, [Text.UTF8Encoding]::new($true))
    Copy-Item -LiteralPath (Join-Path $paintlyRepo 'tools/packaging/THIRD-PARTY-NOTICES.txt') -Destination (Join-Path $paintlyRelease 'THIRD-PARTY-NOTICES.txt')
    Copy-Item -LiteralPath (Join-Path $paintlyRepo 'tools/packaging/licenses') -Destination (Join-Path $paintlyRelease 'licenses') -Recurse

    $paintlyLink = Join-Path $paintlyRelease "$paintlyName.lnk"
    if ($IsWindows) {
        $paintlyShell = New-Object -ComObject WScript.Shell
        try {
            $paintlyShortcut = $paintlyShell.CreateShortcut($paintlyLink)
            $paintlyShortcut.TargetPath = $paintlyExe
            $paintlyShortcut.WorkingDirectory = $paintlyRelease
            $paintlyShortcut.IconLocation = "$paintlyExe,0"
            $paintlyShortcut.Description = "$paintlyName $paintlyVersion"
            $paintlyShortcut.Save()
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($paintlyShortcut)
            $paintlyShortcut = $paintlyShell.CreateShortcut($paintlyLink)
            if (-not (Test-Path -LiteralPath $paintlyLink -PathType Leaf) -or
                $paintlyShortcut.TargetPath -ne $paintlyExe -or
                $paintlyShortcut.WorkingDirectory -ne $paintlyRelease -or
                $paintlyShortcut.IconLocation -ne "$paintlyExe,0") {
                throw 'Weryfikacja skrótu nie powiodła się.'
            }
        } finally {
            if ($paintlyShortcut) { [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($paintlyShortcut) }
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($paintlyShell)
        }
    } else {
        Write-Output "Skrót $paintlyName.lnk pominięty: system nieobsługuje skrótów Windows (utwórz go na Windows 11)."
    }

    # Keep only the newest builds of this application in artifacts/.
    (Get-Item -LiteralPath $paintlyRelease).LastWriteTimeUtc = [DateTime]::UtcNow
    $paintlyOld = Get-ChildItem -LiteralPath $paintlyArtifacts -Directory |
        Where-Object { $_.Name -like "$PackageName-*" } |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -Skip $Keep
    foreach ($paintlyFolder in $paintlyOld) {
        Remove-Item -LiteralPath $paintlyFolder.FullName -Recurse -Force
        Write-Output "Usunięto najstarszy build: $($paintlyFolder.FullName)"
    }

    Write-Output "Gotowe: $paintlyRelease"
    Write-Output "Zachowywane buildy: $Keep (najnowsze w artifacts/)"
    Write-Output "Wymagany .NET Runtime x64: $($paintlyFramework.version) (Microsoft.NETCore.App) lub zgodna aktualizacja tej wersji głównej."
} finally { Pop-Location }
