[CmdletBinding()]
param(
    [switch]$SkipChecks,
    [switch]$Publish,
    [string]$Phase = 'RC',
    [int]$Keep = 3
)

$ErrorActionPreference = 'Stop'
$paintlyRepo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $paintlyRepo
$buildId = $null
$stateUpdated = $false
function Set-BuildResult([string]$result) {
    $code = @'
import json, os, sys
path = "build-state.json"
data = {}
if os.path.exists(path):
    with open(path, "r", encoding="utf-8") as f:
        data = json.load(f)
data["lastResult"] = sys.argv[1]
with open(path, "w", encoding="utf-8") as f:
    json.dump(data, f, indent=2, ensure_ascii=False)
    f.write("\n")
'@
    & python3 -c $code $result
    if ($LASTEXITCODE -ne 0) { Write-Warning "Nie udało się zapisać wyniku w build-state.json." }
}
try {
    if ($Keep -lt 1) { throw 'Liczba zachowywanych buildów musi być większa od zera.' }
    $buildId = (& python3 tools/allocate_build_id.py --phase $Phase).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($buildId)) { throw 'Nie można przydzielić Build ID (build-state.json).' }
    Write-Output "Build ID: $buildId (faza $Phase)"

    & dotnet build Paintly.sln -c Release "/p:BuildId=$buildId" "/p:Phase=$Phase"
    if ($LASTEXITCODE -ne 0) { throw 'Kompilacja nie powiodła się.' }

    if (-not $SkipChecks) {
        & dotnet run --project tests/Paintly.Tests -c Release --no-build
        if ($LASTEXITCODE -ne 0) { throw 'Testy nie przeszły.' }
    }

    $buildFolder = $null
    if ($Publish) {
        $paintlyProject = Join-Path $paintlyRepo 'src/Paintly/Paintly.csproj'
        $paintlyPropertiesJson = & dotnet msbuild $paintlyProject -nologo -getProperty:AssemblyName,Product "/p:BuildId=$buildId" "/p:Phase=$Phase"
        if ($LASTEXITCODE -ne 0) { throw 'Nie można odczytać metadanych projektu.' }
        $paintlyProperties = ($paintlyPropertiesJson -join "`n" | ConvertFrom-Json).Properties
        $paintlyName = $paintlyProperties.Product
        $paintlyAssembly = $paintlyProperties.AssemblyName
        $paintlyArtifacts = Join-Path $paintlyRepo 'artifacts'
        New-Item -ItemType Directory -Path $paintlyArtifacts -Force | Out-Null
        $buildFolder = Join-Path $paintlyArtifacts "$paintlyName-$Phase-$buildId"
        if (Test-Path -LiteralPath $buildFolder) { Remove-Item -LiteralPath $buildFolder -Recurse -Force }
        New-Item -ItemType Directory -Path $buildFolder | Out-Null
        & dotnet publish $paintlyProject -c Release -r win-x64 --self-contained false -p:PublishProfile=WindowsPortable "/p:BuildId=$buildId" "/p:Phase=$Phase" -o $buildFolder
        if ($LASTEXITCODE -ne 0) { if (Test-Path -LiteralPath $buildFolder) { Remove-Item -LiteralPath $buildFolder -Recurse -Force }; throw 'Przygotowanie builda nie powiodło się.' }
        Get-ChildItem -LiteralPath $buildFolder -Filter '*.pdb' -File -Recurse | Remove-Item -Force
        foreach ($required in @("$paintlyAssembly.exe", "$paintlyAssembly.dll", "$paintlyAssembly.deps.json", "$paintlyAssembly.runtimeconfig.json", 'SkiaSharp.dll', 'libSkiaSharp.dll', 'assets/icons/paintly.ico', 'assets/images/logo.png')) {
            if (-not (Test-Path -LiteralPath (Join-Path $buildFolder $required) -PathType Leaf)) { throw "Brakuje pliku: $required" }
        }
        if (Test-Path -LiteralPath (Join-Path $buildFolder 'App')) { throw 'Paczka nie może zawierać dodatkowego folderu App.' }
        $runtime = (Get-Content -LiteralPath (Join-Path $buildFolder "$paintlyAssembly.runtimeconfig.json") -Raw | ConvertFrom-Json).runtimeOptions
        $framework = @($runtime.framework) + @($runtime.frameworks) | Where-Object { $_ -and $_.name -eq 'Microsoft.NETCore.App' } | Select-Object -First 1
        if (-not $framework -or $runtime.includedFrameworks) { throw 'Paczka nie ma oczekiwanej zależności od systemowego .NET Runtime.' }
        $bundled = Get-ChildItem -LiteralPath $buildFolder -File -Recurse | Where-Object { $_.Name -in @('coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll', 'System.Private.CoreLib.dll') }
        if ($bundled) { throw 'W paczce znaleziono nieoczekiwane pliki środowiska .NET.' }
        $exe = Join-Path $buildFolder "$paintlyAssembly.exe"
        $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($exe))
        try { $reader.BaseStream.Position = 0x3c; $reader.BaseStream.Position = $reader.ReadInt32(); if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) { throw 'EXE nie jest aplikacją Windows x64.' } } finally { $reader.Dispose() }
        . (Join-Path $paintlyRepo 'tools/packaging/Write-StartInfo.ps1')
        $runtimeNote = "Paczka jest framework-dependent i wymaga zainstalowanego .NET Runtime 10.0 x64 (Microsoft.NETCore.App, minimum $($framework.version) lub zgodna aktualizacja 10.0.x). Do uruchamiania nie jest potrzebny SDK."
        Write-StartInfo -TemplatePath (Join-Path $paintlyRepo 'tools/packaging/START.txt') -Destination (Join-Path $buildFolder 'START.txt') -AppName $paintlyName -Version "$Phase Build $buildId" -ExeName "$paintlyAssembly.exe" -Phase $Phase -DeploymentMode 'framework-dependent' -RuntimeRequirement $runtimeNote -WindowsHost $IsWindows
        Copy-Item -LiteralPath (Join-Path $paintlyRepo 'tools/packaging/THIRD-PARTY-NOTICES.txt') -Destination (Join-Path $buildFolder 'THIRD-PARTY-NOTICES.txt')
        Copy-Item -LiteralPath (Join-Path $paintlyRepo 'tools/packaging/licenses') -Destination (Join-Path $buildFolder 'licenses') -Recurse
        if ($IsWindows) {
            $shell = New-Object -ComObject WScript.Shell
            $shortcut = $shell.CreateShortcut((Join-Path $buildFolder "$paintlyName.lnk")); $shortcut.TargetPath = $exe; $shortcut.WorkingDirectory = $buildFolder; $shortcut.IconLocation = "$exe,0"; $shortcut.Save()
        } else { Write-Output "Skrót $paintlyName.lnk pominięty: system nieobsługuje skrótów Windows." }
        (Get-Item -LiteralPath $buildFolder).LastWriteTimeUtc = [DateTime]::UtcNow
        $old = Get-ChildItem -LiteralPath $paintlyArtifacts -Directory | Where-Object { $_.Name -like "$paintlyName-$Phase-*" } | Sort-Object LastWriteTimeUtc -Descending | Select-Object -Skip $Keep
        foreach ($folder in $old) { Remove-Item -LiteralPath $folder.FullName -Recurse -Force; Write-Output "Usunięto najstarszy build testowy: $($folder.Name)" }
        Write-Output "Build testowy: $buildFolder (zachowywane: $Keep najnowszych, nie jest to wydanie w Releases/)"
    }

    & python3 -c @'
import datetime, sys
with open("artifacts/build-log.txt", "a", encoding="utf-8") as f:
    f.write(f"{datetime.datetime.now().isoformat(timespec='seconds')} buildId={sys.argv[1]} phase={sys.argv[2]} result=success path={sys.argv[3]}\n")
'@ $buildId $Phase ($buildFolder ?? '')
    Set-BuildResult 'success'; $stateUpdated = $true
    Write-Output "Zakończono: Build $buildId ($Phase)"
} catch {
    if (-not $stateUpdated) { Set-BuildResult 'failed'; $stateUpdated = $true }
    throw
} finally { Pop-Location }
