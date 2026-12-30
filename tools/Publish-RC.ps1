[CmdletBinding()]
param(
    [switch]$SkipChecks,
    [int]$Keep = 3
)
$ErrorActionPreference = 'Stop'
$paintlyRepo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $paintlyRepo
$releaseRoot = $null
$releaseCreated = $false

function Assert-RcPackage([string]$folder, [string]$mode, [string]$buildId, [string]$frameworkVersion = '') {
    $required = @('Paintly.exe', 'Paintly.dll', 'Paintly.deps.json', 'Paintly.runtimeconfig.json', 'SkiaSharp.dll', 'libSkiaSharp.dll',
        'assets/icons/paintly.ico', 'assets/images/logo.png', 'START.txt', 'THIRD-PARTY-NOTICES.txt', 'licenses')
    foreach ($relative in $required) {
        if (-not (Test-Path -LiteralPath (Join-Path $folder $relative))) { throw "Brakuje elementu paczki ($mode): $relative" }
    }
    if (Test-Path -LiteralPath (Join-Path $folder 'App')) { throw "Paczka ($mode) nie może zawierać folderu App." }
    if (Get-ChildItem -LiteralPath $folder -Filter '*.pdb' -File -Recurse) { throw "Paczka ($mode) zawiera pliki .pdb." }

    $runtime = (Get-Content -LiteralPath (Join-Path $folder 'Paintly.runtimeconfig.json') -Raw | ConvertFrom-Json).runtimeOptions
    $coreFiles = @('coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll', 'System.Private.CoreLib.dll')
    if ($mode -eq 'fd') {
        $framework = @($runtime.framework) + @($runtime.frameworks) | Where-Object { $_ -and $_.name -eq 'Microsoft.NETCore.App' } | Select-Object -First 1
        if (-not $framework -or $runtime.includedFrameworks) { throw 'Paczka framework-dependent nie ma oczekiwanej zależności od systemowego .NET Runtime.' }
        if ($frameworkVersion -and [string]$framework.version -ne $frameworkVersion) { throw "Wersja runtime w paczce fd ($($framework.version)) różni się od wersji testowej ($frameworkVersion)." }
        foreach ($name in $coreFiles) { if (Test-Path -LiteralPath (Join-Path $folder $name)) { throw "Paczka framework-dependent zawiera nieoczekiwany plik runtime: $name" } }
    }
    else {
        foreach ($name in $coreFiles) { if (-not (Test-Path -LiteralPath (Join-Path $folder $name) -PathType Leaf)) { throw "Paczka self-contained nie zawiera pliku runtime: $name" } }
    }

    $exe = Join-Path $folder 'Paintly.exe'
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($exe))
    try {
        $reader.BaseStream.Position = 0x3c
        $reader.BaseStream.Position = $reader.ReadInt32()
        if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) { throw "EXE ($mode) nie jest aplikacją Windows x64." }
    }
    finally { $reader.Dispose() }

    $start = [IO.File]::ReadAllText((Join-Path $folder 'START.txt'))
    $modeLabel = if ($mode -eq 'fd') { 'framework-dependent' } else { 'self-contained' }
    if ($start -match '\{\{[A-Z_]+\}\}' -or -not $start.Contains("RC Build $buildId") -or -not $start.Contains($modeLabel)) {
        throw "START.txt ($mode) nie zawiera poprawnej wersji i trybu publikacji."
    }
}

try {
    try {
        & (Join-Path $PSScriptRoot 'Build.ps1') -Publish -SkipChecks:$SkipChecks -Phase 'RC' -Keep $Keep
    }
    catch {
        throw "Nie udało się zbudować i przetestować wersji RC: $($_.Exception.Message)"
    }

    $state = Get-Content -LiteralPath (Join-Path $paintlyRepo 'build-state.json') -Raw | ConvertFrom-Json
    if ($state.lastResult -ne 'success' -or $state.phase -ne 'RC' -or [string]$state.buildId -notmatch '^\d{9}$') {
        throw 'Stan budowania nie potwierdza poprawnego builda RC.'
    }
    $buildId = [string]$state.buildId
    $paintlyName = 'Paintly'
    $assemblyName = 'Paintly'
    $project = Join-Path $paintlyRepo 'src/Paintly/Paintly.csproj'
    $artifact = Join-Path $paintlyRepo "artifacts/$paintlyName-RC-$buildId"
    if (-not (Test-Path -LiteralPath $artifact -PathType Container)) { throw "Brakuje testowej paczki RC: $artifact" }

    $releaseBase = Join-Path $paintlyRepo 'Releases'
    New-Item -ItemType Directory -Path $releaseBase -Force | Out-Null
    $releaseRoot = Join-Path $releaseBase "$paintlyName-RC-$buildId"
    if (Test-Path -LiteralPath $releaseRoot) { throw "Paczka milowa już istnieje i nie zostanie nadpisana: $releaseRoot" }

    $fd = Join-Path $releaseRoot 'windows-x64-fd'
    $sc = Join-Path $releaseRoot 'windows-x64-sc'
    New-Item -ItemType Directory -Path $fd -Force | Out-Null
    $releaseCreated = $true
    New-Item -ItemType Directory -Path $sc -Force | Out-Null

    # Framework-dependent variant: reuse the verified test package produced with the same Build ID.
    Copy-Item -Path (Join-Path $artifact '*') -Destination $fd -Recurse -Force
    $fdLnk = Join-Path $fd "$paintlyName.lnk"
    if (Test-Path -LiteralPath $fdLnk) { Remove-Item -LiteralPath $fdLnk -Force }

    # Self-contained variant: publish the runtime with the same Build ID and packaging metadata.
    & dotnet publish $project -c Release -r win-x64 --self-contained true -p:UseAppHost=true -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishReadyToRun=false -p:DebugType=None -p:DebugSymbols=false "/p:BuildId=$buildId" "/p:Phase=RC" -o $sc
    if ($LASTEXITCODE -ne 0) { throw 'Publikacja self-contained nie powiodła się.' }
    Get-ChildItem -LiteralPath $sc -Filter '*.pdb' -File -Recurse | Remove-Item -Force

    Copy-Item -LiteralPath (Join-Path $paintlyRepo 'tools/packaging/THIRD-PARTY-NOTICES.txt') -Destination (Join-Path $sc 'THIRD-PARTY-NOTICES.txt') -Force
    Copy-Item -LiteralPath (Join-Path $paintlyRepo 'tools/packaging/licenses') -Destination (Join-Path $sc 'licenses') -Recurse -Force
    . (Join-Path $paintlyRepo 'tools/packaging/Write-StartInfo.ps1')
    $runtimeNote = 'Paczka jest self-contained i zawiera wymagane pliki .NET Runtime 10.0 x64. Nie wymaga instalowania .NET Runtime ani SDK.'
    Write-StartInfo -TemplatePath (Join-Path $paintlyRepo 'tools/packaging/START.txt') -Destination (Join-Path $sc 'START.txt') -AppName $paintlyName -Version "RC Build $buildId" -ExeName "$assemblyName.exe" -Phase 'RC' -DeploymentMode 'self-contained' -RuntimeRequirement $runtimeNote -WindowsHost $IsWindows

    if ($IsWindows) {
        foreach ($folder in @($fd, $sc)) {
            $shell = New-Object -ComObject WScript.Shell
            $shortcut = $shell.CreateShortcut((Join-Path $folder "$paintlyName.lnk"))
            $shortcut.TargetPath = Join-Path $folder "$assemblyName.exe"
            $shortcut.WorkingDirectory = $folder
            $shortcut.IconLocation = "$(Join-Path $folder "$assemblyName.exe"),0"
            $shortcut.Save()
        }
    }
    else {
        Write-Output "Skróty $paintlyName.lnk pominięte: system nieobsługuje skrótów Windows."
    }

    $fdRuntime = (Get-Content -LiteralPath (Join-Path $fd 'Paintly.runtimeconfig.json') -Raw | ConvertFrom-Json).runtimeOptions
    $fdFramework = @($fdRuntime.framework) + @($fdRuntime.frameworks) | Where-Object { $_ -and $_.name -eq 'Microsoft.NETCore.App' } | Select-Object -First 1
    if (-not $fdFramework) { throw 'Nie można odczytać wersji runtime z paczki framework-dependent.' }
    Assert-RcPackage -folder $fd -mode 'fd' -buildId $buildId -frameworkVersion ([string]$fdFramework.version)
    Assert-RcPackage -folder $sc -mode 'sc' -buildId $buildId

    & python3 -c @'
import datetime, sys
with open("artifacts/build-log.txt", "a", encoding="utf-8") as f:
    f.write(f"{datetime.datetime.now().isoformat(timespec='seconds')} rcPackage buildId={sys.argv[1]} path={sys.argv[2]} result=success\n")
'@ $buildId $releaseRoot
    if ($LASTEXITCODE -ne 0) { throw 'Nie udało się dopisać paczki RC do artifacts/build-log.txt.' }

    $fdFiles = @(Get-ChildItem -LiteralPath $fd -File -Recurse)
    $scFiles = @(Get-ChildItem -LiteralPath $sc -File -Recurse)
    $fdMb = [math]::Round((($fdFiles | Measure-Object Length -Sum).Sum) / 1MB, 1)
    $scMb = [math]::Round((($scFiles | Measure-Object Length -Sum).Sum) / 1MB, 1)
    $runtimeVersion = [string]$fdFramework.version
    Write-Output "Paczka RC: $releaseRoot"
    Write-Output "  windows-x64-fd: framework-dependent, $($fdFiles.Count) plików, $fdMb MB, wymaga .NET Runtime 10.0 x64 (Microsoft.NETCore.App $runtimeVersion)"
    Write-Output "  windows-x64-sc: self-contained, $($scFiles.Count) plików, $scMb MB, bez zewnętrznego .NET Runtime"
    Write-Output "Paczka RC gotowa."
}
catch {
    if ($releaseCreated -and $releaseRoot -and (Test-Path -LiteralPath $releaseRoot)) {
        Remove-Item -LiteralPath $releaseRoot -Recurse -Force
        Write-Warning "Usunięto niekompletną paczkę RC: $releaseRoot"
    }
    throw
}
finally { Pop-Location }
