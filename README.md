<p align="center"><img src="assets/images/logo.png" width="128" alt="Paintly"></p>

<h1 align="center">Paintly</h1>

<p align="center">
  Offline desktop raster painting application for Windows — brushes, shapes, text, selections and pen/touch input.
</p>

<p align="center">
  Status: <strong>Beta</strong> · Build <strong>261230015</strong> · Windows x64 · framework-dependent
</p>

<p align="center">
  <a href="README.pl.md">Polski</a>
</p>

## Screenshots

Headless renders of the real Avalonia controls (without the native window frame). Full gallery: [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md).

| Main window | Main window — dark |
| :---: | :---: |
| ![Paintly main window](docs/screenshots/main-slim.png) | ![Paintly main window dark](docs/screenshots/main-slim-dark.png) |

| Bucket tool | Text tool |
| :---: | :---: |
| ![Bucket tool](docs/screenshots/slim-bucket.png) | ![Text tool](docs/screenshots/slim-text.png) |

| Compact layout | Settings |
| :---: | :---: |
| ![Compact layout](docs/screenshots/main-compact.png) | ![Settings popup](docs/screenshots/settings-popup.png) |

## Features

- **Painting:** brushes with size, opacity and stabilisation, bucket fill with tolerance, magic wand, eyedropper, shapes, text and eraser.
- **Selections:** lasso, rectangle, move and transform selection, crop, transparent background.
- **Text:** editable text boxes with frame and handles, wrapping, font, size, bold and italic.
- **Images:** open/save images (PNG, BMP and more), transparency, full colour picker with HEX, colour palette, zoom.
- **Interface:** dark theme, 36 DIP title/footer bars, document name with unsaved indicator in the title bar, fit-to-window icon in the footer, compact 48 DIP slim tool rails with shared 16 DIP icons, hideable right settings panel, keyboard shortcuts.
- **Input:** mouse, pen (including pressure on Surface Go 2) and touch; full hardware verification remains with the owner.

## Tech stack

| Area | Details |
| --- | --- |
| Language | C# / .NET 10 |
| UI | Avalonia 12.1.4, Fluent Theme |
| Graphics | SkiaSharp 3.119.4 |
| Platform | Windows x64 (Surface Go 2 at 150% scaling) |
| Build | `YYMMDDNNN` in `build-state.json`; current `Beta · Build 261230015` |

## Build and tests

```powershell
dotnet build Paintly.sln -c Release
dotnet run --project tests/Paintly.Tests -c Release
dotnet run --project tests/Paintly.Tests -c Release -- --screenshot
```

Standard test package: `pwsh -NoProfile -File tools/Build.ps1 -Publish` — builds, runs tests and creates `artifacts/Paintly-Beta-<BuildID>/` (framework-dependent, requires .NET Runtime 10.0 x64; no ZIP or installer). The `.lnk` shortcut is created on Windows only. `Releases/` is reserved for approved milestone packages.

## Limitations

- Recent files, autosave/recovery, export options, pixel grid, view rotation/rulers and multi-document tabs are not implemented yet. Pen pressure, touch gestures and palm rejection still require verification on the Surface Go 2. No installer, code signing or auto-update yet.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/STATUS.md](docs/STATUS.md) · [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md)

## License

MIT — see [LICENSE](LICENSE).

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
