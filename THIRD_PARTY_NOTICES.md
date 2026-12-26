# Third-party notices

Components **shipped** with Glance. Their licence texts are in the `licenses` folder next to `Glance.exe`; Glance's own is in
`LICENSE.txt`.

| Component | Version | License | Source |
|---|---|---|---|
| Windows App SDK (WinUI, InteractiveExperiences, Foundation, Base) | 2.7.2 | MIT-style Microsoft license (accept on restore) | https://github.com/microsoft/WindowsAppSDK |
| Microsoft.Web.WebView2 (transitive via WinUI) | 1.0.3719.77 | BSD-3-Clause-style Microsoft license | https://www.nuget.org/packages/Microsoft.Web.WebView2 |
| Win2D (`Microsoft.Graphics.Win2D`) | 1.4.0 | MIT (source); the NuGet package links to a Microsoft EULA | https://github.com/microsoft/Win2D |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | https://github.com/CommunityToolkit/dotnet |
| Microsoft.Extensions.DependencyInjection | 11.0.1 | MIT | https://github.com/dotnet/runtime |
| Magick.NET-Q16-HDRI-AnyCPU | 15.1.2 | Apache-2.0 | https://github.com/dlemstra/Magick.NET |
| .NET runtime (self-contained) | 10.0.16 | MIT | https://github.com/dotnet/runtime |
| MetadataExtractor | 2.10.0 | Apache-2.0 | https://github.com/drewnoakes/metadata-extractor-dotnet |
| XmpCore (via MetadataExtractor) | 6.1.10.1 | BSD-3-Clause | https://github.com/drewnoakes/xmp-core-dotnet |

Magick.NET's native library bundles, among others (the full list, with versions, licence texts and the exact source commit of
each, is `licenses\Magick.NET-Q16-HDRI-AnyCPU\Notice.txt`):

| Library | Used for | License |
|---|---|---|
| ImageMagick | everything Magick-routed | ImageMagick License |
| libheif | HEIC/HEIF/AVIF container | LGPL-3.0 |
| libde265 | HEVC decode (HEIC) — **decode only, never encode** (R7) | LGPL-3.0 |
| libaom | AV1 decode (AVIF) | BSD-2-Clause |
| libwebp | WebP | BSD-3-Clause |
| libjxl | JPEG XL | BSD-3-Clause |
| LibRaw | camera RAW full decode | LGPL-2.1 or CDDL-1.0 |
| OpenEXR | EXR | BSD-3-Clause |
| librsvg | SVG | LGPL-2.0 |
| GLib, GDK-PixBuf, FriBidi | used by librsvg and text layout | LGPL-2.1 |
| Pango, libcroco | used by librsvg | LGPL-2.0 |
| cairo | used by librsvg | LGPL-2.1 or MPL-1.1 |
| liblqr | content-aware resize (Glance doesn't use it) | LGPL-3.0 |
| Little CMS | ICC transforms | MIT |
| OpenJPEG | JPEG 2000 | BSD-2-Clause |

### LGPL libraries: source and replacement

The LGPL libraries above are linked into `Magick.Native-Q16-HDRI-x64.dll` (or `-arm64.dll`). Glance uses the file unmodified, as
published by Magick.NET, and loads it at run time from its own folder, so a modified build can take its place:

1. Source: https://github.com/dlemstra/Magick.Native/tree/2026.1207.1204 is the version in Magick.NET 15.1.2. Each library's
   source commit is linked in `Notice.txt`.
2. Change the library and build the `Q16-HDRI` variant as described in that repository's `Building.md`.
3. Replace the DLL next to `Glance.exe`. Glance doesn't check it, and its own source is available under the GPL.

When updating Magick.NET, update the link in step 1: the matching version is in `src/Magick.Native/Magick.Native.version` of
the Magick.NET repository.

## Build/test only (not shipped)

| Component | Version | License |
|---|---|---|
| xunit.v3 | 4.0.4 | Apache-2.0 |
| Microsoft.Windows.SDK.BuildTools | 10.0.28000.3231 | Microsoft license |
| Microsoft.Windows.CsWin32 | 0.3.382 | MIT |
