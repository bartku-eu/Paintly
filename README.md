<p align="center"><img src="assets/images/logo.png" width="96" alt="Paintly"></p>

# Paintly

Offline desktop raster painting application for Windows: brushes, shapes, text, selections and pen/touch input. Built with C#, .NET 10, Avalonia and SkiaSharp.

**Status:** Beta · **Build:** 261224006 (Build ID `YYMMDDNNN`) · **Platform:** Windows x64 · **Deployment:** framework-dependent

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
artifacts/Paintly-Beta-261224006/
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

Development builds use a project-wide **Build ID** `YYMMDDNNN` (phase Beta), persisted in `build-state.json` and allocated before compilation by `tools/allocate_build_id.py`. Local test copies are written to `artifacts/Paintly-Beta-<BuildID>/`; only the three newest are kept. `Releases/` is reserved for owner-approved milestone packages (`Releases/Paintly-Beta-<BuildID>/`).

```powershell
pwsh -NoProfile -File tools/Build.ps1 -Publish      # build + tests + local test copy
pwsh -NoProfile -File tools/Publish-Windows.ps1     # same via the Windows publish entry point
```

The `.lnk` shortcut is created only on Windows (skipped with a notice elsewhere). Direct Release builds require `/p:BuildId=...` (the scripts pass it automatically).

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

- Features planned for later stages (recent files, autosave and recovery, export options, pixel grid, view rotation/rulers, multi-document tabs) are not implemented yet. The current milestone display shows **Beta** and the **Build ID**, not a `0.x` version.
- Pen pressure, touch gestures and palm rejection still require physical verification on the owner's Surface Go 2.
- No installer, code signing or auto-update yet.
