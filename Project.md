# Project.md — Paintly Application Specification

> Paintly-specific specification. Universal working rules are in `AGENTS.md`; release rules in `Release.md`; file layout in `Structure.md`; GitHub rules in `Github.md`; visual standards in `Design.md`.

## 1. Application identity

- **Application name:** Paintly
- **Working name / codename:** Paintly
- **Short description:** Offline desktop raster painting application for Windows, built with C#, .NET 10, Avalonia and SkiaSharp.
- **One-sentence purpose:** Paint and edit local images with brushes, shapes, text, selections and clipboard operations without sending anything to a network.
- **Problem being solved:** A compact local painting tool that handles mouse, pen and touch input, including pen pressure, palm rejection and canvas gestures, without cloud services or accounts.
- **Target users:** The owner, working locally on Windows (including a Surface Go 2 with pen); no multi-user or server scenario.
- **Owner's intended use:** Personal drawing, annotation and image editing on Windows tablets and desktops.
- **Starting version / phase:** project is in **RC**; pre-RTM builds use the project Build ID `YYMMDDNNN` (`RC · Build <BuildID>`) and no `0.x` product version. Retired historical labels `0.2.0-beta.1`/`0.4.0-beta.1` are superseded by `Release.md`.
- **Branding/logo supplied:** Yes. New Paintly icon set supplied in `/workspace/Projects/Icons`; canonical files are kept in `assets/`.
- **Reference applications/products:** OneNote (pen latency comparison), classic raster image editors.

## 2. Scope and goals

### 2.1 Main goals

- Reliable local raster painting with mouse, pen and touch.
- A broad but coherent toolset: brushes, pencil, eraser, ink, marker, spray, pastel, watercolour, calligraphy, shapes and text.
- Selection, clipboard, crop, resize, rotate and undo/redo.
- Import and export of common raster formats.
- Fully offline operation with no telemetry, accounts or cloud dependency.

### 2.2 Must-have features

1. New, open and save documents in PNG, JPEG, WebP and BMP; transparent or white backgrounds.
2. Brush family with colour, size, opacity and stroke stabilisation.
3. Shape tools with outline and optional fill.
4. Text tool with font family, size, bold, italic, colour and opacity.
5. Rectangular and lasso selection, move, delete and crop.
6. Clipboard copy, cut and paste of image data.
7. Zoom, pan and fit-to-window without changing document resolution.
8. Undo/redo with a bounded history budget.
9. Pen pressure, optional finger drawing, two-finger pan/zoom and palm rejection.
10. Integrated custom title bar and app-owned dialogs.

### 2.3 Should-have features

1. Persistent user settings.
2. Polish and English localisation.
3. Light, Dark and System theme selection with persistence.
4. About/O programie area with version and build information.
5. Creator/social/support placeholders only when real destinations are supplied.

### 2.4 Later / out of scope

- Layers, filters, animation, cloud sync and accounts.
- Installers, auto-update and public distribution until the owner selects the RTM scope.
- Linux packaging until the owner selects it for RC/RTM.
- Network APIs, telemetry and crash reporting.

### 2.5 Success definition

A user can start Paintly offline, create or open an image, paint with mouse or pen, use shapes, text and selections, undo mistakes, save the result and reopen it without data loss. The application remains usable in compact windows and at common DPI scaling settings.

## 3. Users and workflows

Single local user. No permissions, roles or accounts.

### Workflow 1 — create, paint and save

- **Name:** Create and save a drawing.
- **Starting point:** Application starts with an empty document.
- **User actions:** Choose a tool and colour, paint on the canvas, optionally undo, press Ctrl+S.
- **Application response:** Stroke previews update live; commit adds one history entry and shows the unsaved accent dot next to the document name in the title bar; save writes the selected format atomically. A new document starts as “Bez tytułu” / “Untitled”; the first successful save (or opening an existing file) replaced the title with the file name.
- **Success result:** The saved file reopens correctly; PNG round-trips are pixel-perfect. JPEG and WebP are lossy formats and are checked for correct dimensions and successful decoding.
- **Error/empty/exception cases:** Invalid image data is rejected; a failed save keeps the document dirty and shows an error.

### Workflow 2 — pen and touch on a tablet

- **Name:** Pen painting with touch navigation.
- **Starting point:** A document is open on a touch-capable Windows device.
- **User actions:** Draw with the pen; optionally enable finger drawing; use two fingers to pan and zoom.
- **Application response:** Pen pressure changes stroke width; palm contacts are ignored; second finger cancels the stroke preview and starts navigation.
- **Success result:** Strokes follow the pen tip with bounded latency and gestures preserve pixels and history.
- **Error/empty/exception cases:** Physical pressure, gesture and palm-rejection behaviour still requires verification on the owner's Surface Go 2.

### Workflow 3 — select, edit and clipboard

- **Name:** Select and edit part of an image.
- **Starting point:** A document is open.
- **User actions:** Drag a rectangular selection or draw a lasso; move, delete or crop; copy, cut or paste.
- **Application response:** Selection restricts painting, text, eraser and fill; operations are recorded in history.
- **Success result:** The selection and clipboard behave predictably and undo restores the prior state.
- **Error/empty/exception cases:** Escape cancels the current interaction or clears the selection; pasted images larger than the canvas are clipped.

### Workflow 4 — close with unsaved changes

- **Name:** Protect unsaved work on close.
- **Starting point:** The document has unsaved changes.
- **User actions:** Close the window.
- **Application response:** A confirmation dialog offers save, discard or cancel.
- **Success result:** The document is saved before closing, or the user explicitly discards it.
- **Error/empty/exception cases:** A cancelled or failed save keeps the document open and dirty.

## 4. Functional specification and application logic

### Module: Raster document

- **Purpose:** Own the pixel buffer, size and revision state.
- **Inputs:** Width, height, background colour, decoded image data.
- **Outputs:** SKBitmap snapshots, PNG/JPEG/WebP/BMP output.
- **Rules:** Maximum validated dimensions; BGRA8888 premultiplied working format; atomic file writes.
- **State changes:** Dirty flag, saved revision, undo/redo snapshots.
- **Failure handling:** Reject corrupt, unsupported or oversized images with a clear error.

### Module: Brushes

- **Purpose:** Render classic brush, pencil, eraser, ink, marker, spray, crayon, pastel, watercolour and calligraphy strokes.
- **Inputs:** Pointer path, pressure, size, colour, opacity, stabilisation.
- **Rules:** Live preview is separated from the committed bitmap; stabilisation is zoom-aware and capped near one screen pixel of lag.
- **Acceptance criteria:** Stroke commits once, opacity is applied once, transparent backgrounds are preserved, and undo restores the previous bitmap.

### Module: Shapes and text

- **Purpose:** Draw line, curve, rectangle, rounded rectangle, ellipse, triangle, arrow, polygon, heart, star, diamond, pentagon, hexagon, trapezoid, lightning, speech bubble and cross; place rasterised text.
- **Inputs:** Drag points, polygon vertices, text content, font family/size, bold/italic, colour, opacity, fill flag.
- **Rules:** Escape cancels a preview; Enter/double-click commits a polygon; text is rasterised at the clicked baseline point.
- **Acceptance criteria:** Every advertised shape is selectable and renders with the active colour, thickness and opacity.

### Module: Selection and clipboard

- **Purpose:** Restrict edits to a rectangular or lasso region; move, delete and crop pixels; exchange image data with the system clipboard.
- **Rules:** Selection is preserved across tool changes; without a selection, clipboard operations apply to the whole image; paste lands at the selection or canvas origin and is clipped.
- **Acceptance criteria:** Selection bounds and lasso masks restrict all relevant tools; undo covers move, delete, crop and paste.

### Module: History

- **Purpose:** Undo and redo drawing, editing, clipboard and resize operations.
- **Rules:** Bounded by 128 MB and 100 entries combined; oldest entries are dropped first; returning to the saved revision clears the dirty state.
- **Acceptance criteria:** Undo/redo never corrupts the document and memory use stays within the budget.

### Module: File I/O

- **Purpose:** Open and save raster images.
- **Inputs:** User-selected path and format.
- **Rules:** Use Skia codecs for decoding; save atomically through a temporary file; keep the document dirty if saving fails.
- **Acceptance criteria:** PNG round-trips are pixel-perfect for FHD and 4K; JPEG, WebP and BMP open correctly; temporary files are cleaned up.

### Module: Viewport

- **Purpose:** Zoom 10–150%, pan, fit-to-window and coordinate mapping.
- **Rules:** Zoom and pan never change document resolution; coordinates are converted through DPI and zoom; the canvas can be navigated by touch or scrollbars.
- **Acceptance criteria:** Pointer mapping is correct at 100/125/150/200% DPI and multiple zoom levels.

### Module: App chrome and dialogs

- **Purpose:** Provide the custom title bar, tool rail, settings panel, palette, zoom bar and app-owned dialogs.
- **Rules:** The title bar is integrated with the window surface and shows the brand, a subtle separator dot, the document name and an accent dot for unsaved changes (long names are ellipsized with the full name in a tooltip). Fit-to-window is an icon button in the right side of the footer, next to zoom; dialogs reuse the same chrome and logo, and system file pickers keep the Windows look.
- **Acceptance criteria:** Minimise, maximise/restore, close, drag, double-click and keyboard access work; dialogs open, validate and close predictably.

### 4.1 Global application behaviour

- **Startup:** Creates an empty document and the main window; no network access.
- **First-run:** No onboarding, no settings file.
- **Main window:** Compact layout below 1050 DIP; file commands hide below 1120 DIP; settings panel hides in compact mode.
- **Close:** Unsaved changes require confirmation.
- **Offline:** Fully offline; images stay local.
- **Recovery:** Failed saves keep the document open; undo history is in memory only.
- **Notifications:** Errors use app-owned dialogs, not system toasts.
- **Settings:** Tool choices live in memory for the session; persistence is a known gap.

## 5. UI and visual specification

The shared baseline is `Design.md`. This section records Paintly-specific layout and approved deviations.

### 5.1 Overall UI direction

- **Visual identity/accent colour:** Dark graphite surfaces with a restrained warm accent; light theme uses the same semantic roles.
- **Density:** Compact.
- **Initial window size:** 1240 × 820 DIP.
- **Minimum window size:** 720 × 560 DIP.
- **Special DPI/scaling requirements:** Must remain usable at 100/125/150/200% scaling.
- **Reference screenshots/mock-ups:** `docs/screenshots/` and `docs/SCREENSHOTS.md`.

### 5.2 Navigation model

- **Main navigation:** Left tool rail with full icon + label mode (184 DIP card / 156 DIP rail) and compact icon-only mode (48 DIP card / 36 DIP content rail). Icons use a shared 16 DIP scale in both modes and in the top bar; compact image actions rely on tooltips instead of labels.
- **Tabs:** None.
- **Sidebar:** The tool rail is a navigation sidebar; full mode is always available. Compact cards are 48 DIP wide, narrower than the earlier 58 DIP version while keeping comfortable 36 DIP controls.
- **Settings access:** Right settings panel in full layout (184 DIP) and a 48 DIP slim icon/value rail in compact layout; if the slim rail is hidden, a footer button opens the full tool options dialog.
- **Secondary navigation:** Top file/undo toolbar (36 DIP bar) and bottom palette/zoom bar (36 DIP).

### 5.3 Views and screens

- **Main canvas:** Central drawing surface with checkerboard transparency preview; there is no document header bar between the chrome and the canvas.
- **Tool rail:** Brush group, shape group, selection, move, text, eraser and navigation tools, followed by the image actions; the magic wand uses a four-point star head with a diagonal handle and sparks.
- **Settings panel:** Active tool settings, brush variants, colour and DPI-relevant controls; the compact slim rail uses 36 × 36 DIP buttons, 32 DIP wide vertical sliders, numeric values and tooltips.
- **Bottom bar:** 36 DIP bar with 22 DIP colour swatches, custom-colour gradient button, add-colour button, recent colours, current/secondary colour circles, dimensions and fit-to-window/zoom controls.
- **Zoom bar:** Fit-to-window icon button, zoom controls and status in the footer, aligned with the other 32 DIP footer icon buttons.
- **Dialogs:** New document, settings (compact), colour picker, resize, confirm changes and errors.

### 5.4 Dialogs, menus and overlays

- Custom chrome dialogs share the `ChromeDialog` header and logo.
- Brush and shape groups open pickers on long press or keyboard activation. The shape picker uses square icon-only tiles; each shape name stays available as a tooltip and accessible name.
- The application menu contains file, edit, view, theme and fullscreen entries.
- Confirmation, validation and dismissal rules are implemented in the owning dialog.

### 5.5 UI interactions

- Keyboard: Ctrl+N/O/S, Ctrl+Shift+S, Ctrl+Z/Y, Ctrl+C/X/V, Ctrl+A/D, Ctrl+0.
- Pen: pressure-sensitive width; inverted pen acts as a temporary eraser.
- Touch: optional finger drawing; two-finger pan/zoom; palm rejection.
- Mouse: standard drawing and navigation; scrollbars auto-hide while idle.

### 5.6 Project-specific design exceptions

| Exception | Reason | Status |
|---|---|---|
| Initial window 1240 × 820 and minimum 720 × 560 instead of 1000 × 680 / 640 × 420 | The canvas, tool rail, settings panel and palette need more room | Approved project layout; documented here |
| Title and footer bars 36 DIP instead of 40 DIP | Compact single-row chrome with 32 DIP controls fits the logo, file commands, undo/redo and window controls without crowding; the footer uses the same geometry | Approved project layout; documented here |
| Compact slim rails 48 DIP wide with 16 DIP icons and 36 DIP controls | 1 DIP border + 5 DIP padding + 36 DIP content. A middle ground between the earlier 58 DIP panels and the too-narrow 36 DIP attempt. Slim rails show icons, numeric values and tooltips; labels stay in full mode. Touch targets remain slightly below the 44 DIP guideline, so the owner verifies touch on Surface Go 2 | Approved project layout; documented here |

## 6. Data, storage and integrations

- **Data stored locally:** User image files only.
- **Storage technology:** SkiaSharp bitmaps and standard file formats.
- **Data location:** User-selected paths.
- **Configuration/settings location:** None (in-memory only).
- **User data location:** User-selected files; temporary files in the OS temp directory.
- **Import formats:** PNG, JPEG, WebP, BMP and other Skia-decodable raster formats.
- **Export formats:** PNG, JPEG, WebP, BMP.
- **Network/API integrations:** None.
- **External services:** None.
- **Authentication:** None.
- **Secrets/credentials handling:** No secrets are used or stored.
- **Offline and reconnect behaviour:** Fully offline; no reconnect logic.
- **Backup/restore requirements:** The user is responsible for file backups.
- **Data migration/versioning:** No application data store; file formats are standard.

## 7. Settings and localization

- **Required settings:** Pen pressure, finger drawing, palm protection, layout mode, sidebar visibility, stroke stabilisation, active brush/shape variant, alpha move, wand contiguity, colour, theme and language.
- **Default settings:** Pen pressure on, palm protection on, finger drawing off, Dark theme, Polish language, blue primary colour, classic brush.
- **Settings persistence:** Atomic JSON at `%LOCALAPPDATA%\Paintly\settings.json`; a damaged file is preserved as `settings.json.damaged` and defaults are used.
- **Language behaviour:** Polish and English, switchable at runtime and persisted.
- **Additional languages:** None planned for RC.
- **Theme behaviour:** Dark (default), Light and System; selection is persisted and applied at startup.
- **Project-specific theme requirements:** Both themes must keep the canvas, checkerboard, selection and tool colours legible.

## 8. About and creator information

- **Application version/build display:** About is one two-pane card (Design.md §5.7) with separate **Wersja**/**Version** and **Build** fields read from `AppInfo` (phase `RC` before RTM, nine-digit Build ID); no hardcoded values and no combined badge. Developer is **BARTKU.EU**; the former working name BARTKU DEV STUDIO is retired and not displayed.
- **Layout:** wide dialog 760×520 DIP with a flexible 1.5:1 two-pane split and a 1 DIP vertical separator; below 560 DIP of available width the panes stack vertically with a horizontal separator, 16 DIP padding and a 48 DIP logo. Logo is 56 DIP wide and pane padding 24/20 DIP on wide layouts. Technical licence information stays below the card as muted content and the dialog scrolls instead of clipping. Closing uses only the shared title-bar X; there is no duplicate bottom Close button.
- **Creator website:** `https://bartku.eu` — active icon link, tooltip and accessible name, opened in the system browser from About.
- **GitHub:** `https://github.bartku.eu` — active icon link, tooltip and accessible name, opened in the system browser from About.
- **Facebook:** Inactive slot labelled `wkrótce`/`Coming soon`; no address supplied and no invented URL.
- **X:** Inactive slot labelled `wkrótce`/`Coming soon`; no address supplied and no invented URL.
- **Retired placeholders:** Instagram, “Wesprzyj projekt”/support and old “no address yet” buttons are removed from About rather than kept as disabled controls.
- **Copyright:** `© {current year} BARTKU.EU` pinned to the bottom of the creator pane.
- **Localization:** Polish and English labels, slots and accessible names switch live with the application language.
- **Credits/third-party acknowledgements:** `tools/packaging/THIRD-PARTY-NOTICES.txt` and `tools/packaging/licenses/`.

Do not invent URLs or clickable destinations.

## 9. Technology and architecture

- **Required language/framework:** C# / .NET 10.
- **UI framework:** Avalonia 12.1.4.
- **Target .NET version:** .NET 10.
- **Architecture/modules:** `Brushes`, `Drawing`, `Input`, `Models`, `Services`, `Themes`, `Tools`, `ViewModels`, `Views`.
- **Key services/interfaces:** `ImageFileService`, `IDocumentDialogs`, `RuntimeAssets`.
- **Data access approach:** Direct SkiaSharp raster access; no database.
- **Background processing:** None; rendering is synchronous on the UI thread.
- **Logging/diagnostics:** Console output from the test harness; no application logging.
- **Required libraries/SDKs:** Avalonia.Desktop, Avalonia.Themes.Fluent, SkiaSharp.
- **Prohibited dependencies/approaches:** Cloud services, telemetry, moving runtime DLLs away from the app host. The approved self-contained RC variant bundles the .NET runtime beside the apphost as a separate deployment variant.
- **Performance/resource limits:** Validated maximum document dimension; 128 MB / 100-entry history budget; target is responsive strokes on the owner's Surface Go 2.
- **Security/privacy constraints:** No network access, no accounts, no secrets; images remain local.
- **Known technical risks:** Physical pen/touch behaviour is unverified; SkiaSharp native binaries must match the target; packaging is currently produced on Linux, so native Windows launch verification is required on Windows.

## 10. Platforms and deployment

- **Development environment:** Windows 11 is the target development and verification environment. Current automation runs on Linux; this is a documented limitation, not a claim of native Windows verification.
- **Development-stage local build copy:** Windows x64, Release, framework-dependent, folder `artifacts/Paintly-RC-<BuildID>/` with `Paintly.exe` at the package root; the build script keeps only the three newest test copies in `artifacts/` (not official releases).
- **RC package set:** `Releases/Paintly-RC-<BuildID>/windows-x64-fd` (framework-dependent) and `Releases/Paintly-RC-<BuildID>/windows-x64-sc` (self-contained), produced by `tools/Publish-RC.ps1` using one Build ID and the same packaging metadata. Folders are not ZIP archives by default.
- **RTM targets:** To be selected by the owner; Windows is the current focus, Linux is not yet approved.
- **RTM deployment variants:** To be selected at RTM per `Release.md`; RC covers both Windows x64 variants.
- **Other architectures/platforms:** None approved.
- **Native/system prerequisites:** Framework-dependent variant needs .NET Runtime 10 x64 (`Microsoft.NETCore.App`, 10.0.0 or compatible 10.0.x); self-contained variant bundles the .NET 10 runtime and needs no separate runtime installation.
- **Installer or portable expectations:** No installer yet. RTM installers and portable ZIPs will follow `Release.md` when the owner selects the scope.
- **Auto-update expectations:** None.

## 11. Supplied assets and references

| File/asset | What it contains | Intended use | Target location | Notes |
|---|---|---|---|---|
| `assets/icons/paintly.ico` | Multi-size ICO (16–256 px) | EXE icon, window icon, dialogs | `assets/icons/` | Canonical application icon |
| `assets/images/logo.png` | 256 × 256 PNG, transparent | Header and dialog logo | `assets/images/` | Copied beside the published app |
| `assets/icon.png` | 128 × 128 PNG | OpenCode project chat icon | `assets/` | Local metadata; not published |
| `docs/screenshots/*.png` | Real headless UI screenshots | Visual verification and documentation | `docs/screenshots/` | Regenerate when appearance changes |
| `docs/SURFACE-TESTS.md` | Hardware test checklist | Pen/touch verification plan | `docs/` | Not a claim of completed testing |

## 12. Development stages

| Stage | Phase | Goal | Deliverables | Status |
|---|---|---|---|---|
| 1–3.1 | Pre-Alpha/Alpha | Shell, canvas, core tools, brushes and shapes | Working editor, first accepted milestones | Complete |
| 4 | Alpha | Artistic brushes and stroke refinement | Brush family and regression checks | Complete |
| 5 | Beta | Pen pressure, touch and gestures | Input policy, palm rejection, gestures | Complete |
| 6 | Beta | Stabilisation, UI refresh, colour palette and release preparation | Refined UI, colour picker, package | Complete (0.1.x) |
| 7 | Beta | Adopt the universal project standard and restructure the repository/package | Standard documents, `assets/`, `tools/`, flat release folder, version `0.2.0-beta.1` | Complete; awaiting owner acceptance |
| 8 | Beta | Standard compliance: persistent settings, Light/Dark/System, PL/EN, About | Settings store, localisation, theme selection, About dialog | Complete |
| 9 | RC | Production-test candidate | Scope freeze and RC package set (Windows x64 framework-dependent + self-contained) | RC Build 261230034 published as GitHub Release rc-261230034 (ZIPs, repository public); awaiting owner Windows verification |
| 10 | RTM | Final release | Installers, portable packages, release notes | Awaiting owner decision |

## 13. Acceptance criteria

### Application-wide criteria

- [x] The application builds in Release with zero warnings.
- [x] The full automated suite passes.
- [x] The application runs offline and writes only user-selected files.

### Functional criteria

- [x] Brush, shape, text, selection, clipboard, resize and history workflows pass automated checks.
- [ ] Physical pen pressure, touch gestures and palm rejection verified on Windows hardware.

### Visual criteria

- [x] The custom title bar and dialogs render correctly in headless screenshots.
- [x] Light/Dark headless screenshots render and theme selection persists in settings.
- [x] English localisation covered by translation-coverage tests and `main-en.png`.
- [ ] System theme and native Windows chrome verified on a real Windows machine.

### Reliability, performance and security criteria

- [x] PNG round-trips and corrupt-file handling pass.
- [x] History budget is enforced.
- [x] Settings store, tool presets and colour persistence covered by automated tests.
- [ ] Startup, shutdown and settings persistence verified on real Windows at RC.

### Platform and release criteria

- [x] Windows x64 framework-dependent publish is produced and inspected.
- [x] Windows x64 self-contained publish is produced and inspected.
- [x] RC Build 261230034 prepared in `Releases/Paintly-RC-261230034/` as framework-dependent and self-contained ZIPs; published on GitHub Releases as `rc-261230034`; repository made public on explicit owner request.
- [ ] Both RC packages launch on a real Windows 11 machine.
- [ ] RTM targets and installer formats selected by the owner.

## 14. Known issues, assumptions and open decisions

| Item | Type | Impact | Proposed default or resolution | Owner decision |
|---|---|---|---|---|
| Physical pen/touch not verified | Known issue | Cannot claim hardware behaviour | Test on Surface Go 2 before RTM | Pending |
| Native Windows RC launch not verified in the build container | Known issue | Linux-built packages cannot be executed here | Owner runs both RC variants on Windows 11 and reports the result | Pending |
| No installer, signing or auto-update | Known issue | Packages are unsigned portable folders | Decide at RTM; installer requires Windows tooling or CI | Pending |
| Window and chrome proportions differ from baseline | Approved deviation | Larger canvas workspace; compact 36 DIP title/footer bars, 48 DIP compact rails and shared 16 DIP icon scale | Keep and document | Approved |
| Flat package root | Approved deviation | .NET host probing requires it | Keep DLLs beside EXE | Approved |
| Shortcut inside package | Project convention | Convenience on Windows | Keep `Paintly.lnk` beside `Paintly.exe` | Approved |
| RTM targets/installers undecided | Open decision | Blocks RTM packaging only | Ask at RC | Pending |
| Packaging runs on Linux | Known limitation | Native Windows launch unverified | Verify on Windows before RC | Pending |

## 15. Project-specific rules and approvals

- **Approved deviations:**
  - The package folder uses a flat .NET publish layout: `Paintly.exe`, managed DLLs, native libraries and `Paintly.runtimeconfig.json` stay at the package root because the .NET host requires them there.
  - The package includes `assets/` for runtime-loaded branding, `START.txt`, `THIRD-PARTY-NOTICES.txt`, `licenses/` and `Paintly.lnk`.
  - The initial window is larger than the shared baseline; the title bar and footer are compact 36 DIP bars (baseline 40 DIP), and compact slim tool rails are 48 DIP wide with 16 DIP icons and 36 DIP controls.
  - The automated suite is one console project (`tests/Paintly.Tests`) that runs headless UI checks in an isolated process instead of two separate test projects.
  - The default theme is Dark while the compliance stage is pending.
- **Explicitly prohibited behaviour:** Cloud upload, telemetry, accounts, moving runtime DLLs into `lib/` without a tested probing configuration, publishing packages to GitHub Releases without approval.
- **Owner-approved technical choices:** C#/.NET 10/Avalonia/SkiaSharp; Windows x64; framework-dependent development packages; RC package set includes framework-dependent and self-contained folders in `Releases/Paintly-RC-<BuildID>/`; development-stage package is a folder, not a ZIP.
- **Approval required before:** RTM packaging, installers, licence selection, public repository changes, destructive repository migrations.
- **Other project-specific instructions:** Keep `docs/STATUS.md` as the running status log and `docs/RELEASE-CHECKS.md` as the validation record. Regenerate headless screenshots whenever the appearance changes.
