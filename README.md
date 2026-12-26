<p align="center">
  <img src="src/Glance.App/Assets/logo-128.png" width="96" alt="Glance logo">
</p>

<h1 align="center">Glance</h1>

<p align="center">
  <b>Install once, open everything — instantly.</b><br>
  A fast, free and open-source image viewer for Windows 10 and 11.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Download the latest release</b></a>
  &nbsp;·&nbsp;
  <a href="README.tr.md">Türkçe</a>
</p>

![Glance showing a photo with ambient light and the filmstrip](site/screenshot.jpg)

## Why Glance?

- **Opens what Windows can't.** HEIC from your iPhone, AVIF, WebP, JPEG XL, camera RAW, Photoshop files, HDR/EXR — no Microsoft Store codec extensions, nothing else to install.
- **Fast.** Images are decoded at screen size on a background thread, rendered on the GPU, and the next 16 photos in the direction you're browsing are prepared ahead of time. A small dot in the filmstrip shows which ones will open instantly.
- **Explorer thumbnails** for the formats Windows normally shows as a blank icon.
- **Private.** No telemetry, no account, no network access. Your photos never leave your PC.
- **Free and open source** under the GPL-3.0.

## Features

| | |
|---|---|
| **Viewing** | Zoom around the cursor, pan with momentum, fit / 100 % toggle, rotate, flip (**H** / **V**), transparency checkerboard, full screen, touch and touchpad gestures |
| **Browsing** | Folder navigation sorted by name, date or size, card filmstrip that keeps the current photo centred, swipe with a finger or two touchpad fingers, drag & drop, clipboard paste (**Ctrl+V**), recent files, multi-page PDF & TIFF navigation, single window |
| **Looks** | Mica / Acrylic backdrop, ambient light that picks up the photo's colours, spring-driven transitions (slide, cross-fade, zoom, parallax — pick one in Settings; Windows "animation effects" off is respected), film strip cards that grow into the full image, system / light / dark theme, responsive toolbar |
| **Zen mode** | No window frame, title bar or buttons — just the photo. Controls appear only at the bottom edge (**Z**) |
| **Gallery** | The whole folder as a grid of thumbnails that ripples in from the current photo; resize with + / − or Ctrl+wheel, open one and it grows into the full view (**G**) |
| **Slideshow** | Full screen with configurable interval and optional Ken Burns drift (**S**) |
| **Info panel** | Live RGB histogram, camera, lens, exposure (f-number · shutter · ISO · focal length), date taken, GPS location (**I**) |
| **Editing** | Lossless JPEG rotation, interactive crop with handles & aspect ratios (**C**), rename (**F2**), save as JPEG / PNG / WebP / AVIF / JPEG XL / TIFF / BMP with quality and resize (**Ctrl+S**). Originals are never overwritten silently: in-place saves move the original to the Recycle Bin first |
| **Compare** | Two photos side by side with synchronised zoom and pan (**K**) |
| **Loupe** | 8× magnifier with colour picker; click copies `#RRGGBB` (**L**) |
| **Colour theme** | The photo's dominant colours plus a colour-wheel harmony (complementary, triad, …) in the info panel; copy or save the whole theme as CSS custom properties, a Tailwind v4 `@theme` block, SCSS variables, JSON or a plain hex list |
| **Animation** | GIF and animated WebP with play / pause and frame stepping |
| **Colour** | Embedded ICC profiles converted to sRGB (iPhone Display P3 looks right), HDR tone-mapped |
| **Safety net** | Delete goes to the Recycle Bin with a 5-second undo |
| **Settings** | Theme, mouse wheel mode (zoom vs. browse), ambient light, filmstrip, checkerboard, slideshow, sort order, and Windows default-app registration (**Ctrl+,**) |
| **Languages** | English and Turkish |

## Supported formats

| Kind | Formats |
|---|---|
| Everyday | JPEG, PNG / APNG, GIF, BMP, TIFF (multi-page), ICO |
| Modern | **HEIC / HEIF**, **AVIF**, **WebP**, **JPEG XL**, JPEG XR, JPEG 2000, QOI |
| Camera RAW | CR2, CR3, NEF, NRW, ARW, DNG, RAF, ORF, RW2, PEF, SRW, 3FR, IIQ, X3F and more — the camera's preview appears instantly, full RAW development when you zoom in |
| Pro & creative | PSD / PSB, TGA, EXR, Radiance HDR, SVG, DDS, PCX, PNM |
| Older & specialist | XPM / XBM, SGI, Sun raster, WBMP, MNG / JNG, DPX, Cineon, FITS, CUR (cursors), JPX / JPM |
| Documents | PDF (multi-page), Illustrator `.ai` saved PDF-compatible, EPS with an embedded preview — through Windows' own PDF renderer, never Ghostscript |

Glance never *writes* HEIC (patent-encumbered); it reads it.

## Keyboard shortcuts

Press **?** in the app to see them all.

| Keys | Action |
|---|---|
| ← → · PgUp PgDn | Previous / next image |
| Home · End | First / last image in the folder |
| [ ] · Alt+←/→ | Previous / next page (PDF, TIFF) |
| Mouse wheel · + − | Zoom (or browse when configured in Settings) |
| 0 · 1 · double-click | Fit to window · actual size · toggle |
| R · Shift+R · H · V | Rotate right / left · flip horizontal / vertical |
| F · F11 · Esc | Full screen / leave |
| Z | Zen mode |
| G | Gallery |
| S | Slideshow |
| B | Ambient light on / off |
| I | Info panel |
| C · F2 · Ctrl+S | Crop · Rename · Save as |
| K · L | Compare · Loupe and colour picker |
| Space · , · . | Play / pause animation · previous / next frame |
| Del · Ctrl+Z | Move to Recycle Bin · undo |
| Ctrl+C · Ctrl+Shift+C · Ctrl+V | Copy image · copy file path · paste image |
| Ctrl+O · Ctrl+E · Ctrl+, | Open · show in File Explorer · Settings |

## Install

Download from the [latest release](../../releases/latest):

- **`Glance-x.y.z-x64-setup.exe`** — recommended. Installs for your user only (no administrator rights), adds Glance to *Open with* and to *Settings › Apps › Default apps*, and enables Explorer thumbnails. Uninstall from *Settings › Apps* like any other app.
- **`Glance-x.y.z-x64-portable.zip`** — unzip anywhere and run `Glance.exe`. The first-run dialog offers the same integration; `Glance.exe --unregister` removes it.
- **ARM64** builds (Surface Pro X, Snapdragon laptops) are next to them.

> The installer isn't code-signed yet, so Windows SmartScreen may warn on first launch. Choose **More info → Run anyway**. Every release is built from this repository by GitHub Actions — you can check the build log for each download.

**Requirements:** Windows 10 version 1809 or later, or Windows 11. Nothing else — the .NET runtime and every decoder are included.

### Make Glance your default viewer

Windows lets only you choose default apps. On first launch Glance offers to open *Settings › Default apps* directly on its own page (Windows 11); pick Glance there and set it as default.

## Privacy

Glance makes no network connections. There is no telemetry, no update check, no account. The only time a browser opens is when you click "Open in map" in the info panel. Settings, error logs and temporary working files stay strictly inside Glance's own folder (`data\`), leaving nothing behind in AppData, Temp or Windows Recent. Images pasted with Ctrl+V are saved there too and deleted once they have gone 30 days without a change; use *Save as* to keep one.

## Build from source

Requirements: Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download), and for the Explorer thumbnail DLL the Visual Studio C++ build tools (NativeAOT linker).

```bash
dotnet build src/Glance.App
```

Release build exactly as GitHub Actions does it (trimmed, self-contained, with the thumbnail handler):

```bash
dotnet publish src/Glance.App -c Release -r win-x64 -o out/Glance
```

Every merge to `main` that changes the app publishes a new release automatically: `.github/workflows/release.yml` picks the next version, runs the tests, builds the x64 and ARM64 installers and portable zips, and attaches them to a GitHub Release with generated notes. The version is a patch bump by default; label the pull request `release:minor` (or `enhancement`) or `release:major` for a bigger jump, or `skip-release` to merge without releasing. Raising `<Version>` in `Directory.Build.props` or pushing a tag such as `v1.0.0` sets the version by hand.

## How it's built

| Project | What it does |
|---|---|
| `src/Glance.App` | WinUI 3 app: Win2D canvas, view model, single-instance activation, registration |
| `src/Glance.Core` | No UI: folder navigation and file watching, memory-bounded LRU cache, prefetch order, settings |
| `src/Glance.Imaging` | Decoders: WIC (through generated COM), Magick.NET for everything else, RAW preview scanner, metadata, editing |
| `src/Glance.Thumbnails` | Explorer thumbnail handler compiled with NativeAOT (no .NET runtime loaded into Explorer's host) |

## Contributing

Bug reports and pull requests are welcome. Translations live in `src/Glance.App/Strings/<language>/Resources.resw`; copy `en-US` to add a language.

Found a security problem? Please [report it privately](../../security/advisories/new) instead of opening an issue.

## License

Glance is free software under the **GNU General Public License v3.0 or later** — see [LICENSE](LICENSE).
The Glance name and logo are not covered by that license.
Bundled third-party components and their licenses: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
The sample photo in the screenshot is from [raw.pixls.us](https://raw.pixls.us) (CC0).
