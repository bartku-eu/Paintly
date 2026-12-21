<p align="center"><img src="assets/images/logo.png" width="96" alt="Paintly"></p>

# Paintly

Offline desktop raster painting application for Windows: brushes, shapes, text, selections and pen/touch input. Built with C#, .NET 10, Avalonia and SkiaSharp.

**Status:** Beta · **Version:** 0.4.0-beta.1 · **Platform:** Windows x64 · **Deployment:** framework-dependent

## Build and test

```powershell
dotnet build Paintly.sln -c Release
dotnet run --project tests/Paintly.Tests -c Release
```

Headless UI screenshots:

```powershell
dotnet run --project tests/Paintly.Tests -c Release -- --screenshot
```

## Local Windows package

The development package is a folder, not a ZIP:

```text
artifacts/Paintly-0.4.0-beta.1/
├── Paintly.exe
├── Paintly.dll
├── Paintly.deps.json
├── Paintly.runtimeconfig.json
├── assets/
│   ├── icons/paintly.ico
│   └── images/logo.png
├── licenses/
├── START.txt
├── THIRD-PARTY-NOTICES.txt
└── Paintly.lnk
```

Run `Paintly.exe` or `Paintly.lnk`. The package requires **.NET Runtime 10.0 x64** (`Microsoft.NETCore.App`, 10.0.0 or a compatible 10.0.x update).

Standard builds are written to `artifacts/Paintly-<Version>/`; only the three newest builds are kept and the oldest is removed automatically. Rebuild with:

```powershell
powershell -NoProfile -File tools/Publish-Windows.ps1
```

The script also runs on Linux with `pwsh`; the `.lnk` shortcut is created only on Windows (and skipped with a notice elsewhere).

## Documentation

- [Project specification](Project.md)
- [Release rules](Release.md)
- [Repository and package layout](Structure.md)
- [GitHub rules](Github.md)
- [Design system](Design.md)
- [Status](docs/STATUS.md)
- [Release checks](docs/RELEASE-CHECKS.md)
- [Screenshots](docs/SCREENSHOTS.md)
- [Surface hardware tests](docs/SURFACE-TESTS.md)

## Current limitations

- Features planned for stages 10–14 (recent files, autosave and recovery, export options, pixel grid, view rotation/rulers, multi-document tabs) are not implemented yet.
- Pen pressure, touch gestures and palm rejection still require physical verification on the owner's Surface Go 2.
- No installer, code signing or auto-update yet.
