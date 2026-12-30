<p align="center"><img src="assets/images/logo.png" width="128" alt="Paintly"></p>

<h1 align="center">Paintly</h1>

<p align="center">
  Offline desktop raster painting application for Windows — brushes, shapes, text, selections and pen/touch input.
</p>

<p align="center">
  Status: <strong>RC</strong> · Build <strong>261230025</strong> · Windows x64 · framework-dependent + self-contained
</p>

<p align="center">
  <a href="README.pl.md">Polski</a>
</p>

## Release candidate

Build `261230025` is the Windows x64 release candidate. Two local package variants are prepared in `Releases/Paintly-RC-261230025/` (not committed to Git and not a GitHub Release):

| Folder | Runtime requirement |
| --- | --- |
| `windows-x64-fd` | Framework-dependent: install .NET Runtime 10.0 x64 (`Microsoft.NETCore.App` 10.0.0 or a compatible 10.0.x update). |
| `windows-x64-sc` | Self-contained: bundles the required .NET 10 runtime; no separate .NET installation is needed. |

Keep the entire package folder together with `assets/` and `licenses/`, then run `Paintly.exe`. Packages prepared on Linux do not include the `Paintly.lnk` shortcut; create a shortcut on Windows if desired. Builds and automated checks ran on Linux. Native Windows launch, display scaling, real pen/touch behaviour and the Surface Go 2 checks remain owner verification.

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

| About — light | About — dark |
| :---: | :---: |
| ![About panel, light theme](docs/screenshots/about.png) | ![About panel, dark theme](docs/screenshots/about-dark.png) |

## Features

- **Painting:** brush family with size, opacity and stabilisation; bucket fill with tolerance; magic wand; eyedropper with secondary-colour right-click; shapes; editable text; eraser; gold and rainbow paint styles.
- **Selections and clipboard:** rectangular and lasso selection, move with transparent-background mode, crop, rotate, flip, resize, copy, cut, paste, undo and redo with a bounded history.
- **Text:** editable text boxes with a dashed frame and handles, wrapping, font family, size, bold, italic, opacity and colour.
- **Images:** open and save PNG with transparency, JPEG and BMP on white, and WebP; atomic saves keep the document dirty on failure.
- **Interface:** Polish/English localisation, Dark/Light/System theme, persistent settings and per-tool presets in `%LOCALAPPDATA%\Paintly\settings.json`, custom and recent colours, colour picker with HEX, two-pane About dialog with separate Version and Build fields, active website/GitHub links, inactive Facebook/X “coming soon” slots and responsive narrow layout, 36 DIP title/footer bars, document name with unsaved dot in the title bar, 48 DIP compact slim tool rails, hideable right settings panel and keyboard shortcuts.
- **Input:** mouse, pen pressure, palm rejection, optional finger drawing and two-finger pan/zoom.

## Tech stack

| Area | Details |
| --- | --- |
| Language | C# / .NET 10 |
| UI | Avalonia 12.1.4, Fluent Theme |
| Graphics | SkiaSharp 3.119.4 |
| Platform | Windows x64 (Surface Go 2 at 150% scaling) |
| Build | `YYMMDDNNN` in `build-state.json`; current `RC · Build 261230025` |

## Build and tests

```powershell
pwsh -NoProfile -File tools/Build.ps1 -Publish   # build + tests + artifacts/Paintly-RC-<BuildID>/
pwsh -NoProfile -File tools/Publish-RC.ps1       # build + tests + Releases/Paintly-RC-<BuildID>/ (fd + sc)
dotnet run --project tests/Paintly.Tests -c Release --no-build -- --screenshot
```

`Build.ps1` allocates a new `YYMMDDNNN` Build ID, records it in `build-state.json` and keeps the current test package plus at most two previous builds in `artifacts/`. `Publish-RC.ps1` produces the Windows x64 RC milestone folder with both framework-dependent and self-contained variants. `artifacts/` is for development test packages; `Releases/` is reserved for final publish-ready packages and also keeps only the current package plus at most two previous ones.

## Limitations

- Recent files, autosave/recovery, export options, pixel grid, view rotation/rulers and multi-document tabs are not implemented yet.
- Native Windows launch, real Windows display scaling and pen/touch/palm-rejection behaviour on the Surface Go 2 still require owner verification.
- No installer, code signing or auto-update yet; no GitHub Release is published for this RC.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [docs/STATUS.md](docs/STATUS.md) · [docs/RELEASE-CHECKS.md](docs/RELEASE-CHECKS.md) · [docs/SCREENSHOTS.md](docs/SCREENSHOTS.md) · [docs/SURFACE-TESTS.md](docs/SURFACE-TESTS.md)

## License

MIT — see [LICENSE](LICENSE).

© 2026 BARTKU.EU · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
