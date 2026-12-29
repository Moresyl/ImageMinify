# ImageMinify

![License](https://img.shields.io/github/license/Moresyl/ImageMinify)
![.NET](https://img.shields.io/badge/.NET-10.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey)
![UI](https://img.shields.io/badge/UI-WPF-blueviolet)

[中文](README.md) | English

A Windows desktop image compressor built with C# WPF. Three independent JPEG / PNG / WebP pipelines, target-size search, parallel batches, resizing, metadata control, and a before/after comparison view.

## Related Projects

This project has two versions for different use cases:

| Version | Description | Repository |
|---------|-------------|------------|
| **Desktop** | Current project, C# WPF desktop application | [ImageMinify](https://github.com/Moresyl/ImageMinify) |
| **Web** | React + FastAPI online image compression tool | [snapimg](https://github.com/Moresyl/snapimg) |

## Features

- **Multiple formats**: Reads JPEG / PNG / BMP / WebP, writes JPEG / PNG / WebP or keeps the original format
- **Target size**: Enter a size in KB and the engine bisects for the highest quality that still fits — no manual trial and error
- **Presets** include Web, Social, Archive and Smallest. Hover over a preset to see its settings.
- **Verified reuse** checks the settings and SHA-256 hashes of both source and output before reusing a file in the same session. Overwrite mode always bypasses reuse.
- **Parallel batches**: Encodes one image per core, cancellable, and results already finished are kept
- **Resizing**: By longest edge in pixels or by percentage; images already smaller than the target are never upscaled
- **Four output destinations**: Suffix, a `compressed` sub-folder, a chosen output folder (mirroring sub-directories), or overwrite in place
- **Skip when larger**: Re-encoding an already-optimised image usually grows it — the original is kept instead by default
- **Metadata control**: Reduce camera / date / software information or strip EXIF, IPTC and XMP while retaining the ICC display profile to prevent colour shifts
- **Before/after view**: Any result row opens a wipe comparison — drag anywhere on the picture to inspect the difference pixel by pixel. Scroll to magnify up to 1:1 and beyond, where the picture is drawn nearest-neighbour so the ringing and blocking the encoder left are visible as they are; transparency shows over a checkerboard
- **CSV report**: Exports original/compressed size, ratio, dimensions, quality, elapsed time and errors per file
- **Native acceleration**: imagequant / MozJPEG / oxipng are used automatically when present, with an ImageSharp fallback when they are not
- **Complete English and Chinese UI**: Switch language in Settings; the main view, settings, updater, dialogs, and error messages all change immediately without restarting or interrupting a run
- **Light and dark themes**: Persisted with your choice; the UI is built from custom control templates with consistent type sizes and spacing
- **Settings center**: Manage language, theme, automatic update checks, support, and diagnostics in one place
- **One-click updates**: See the installed version, check GitHub Releases, read bilingual release notes, and download/restart into an update from inside the app
- **Copyable diagnostics**: Error dialogs copy a redacted report with app version, OS, architecture, runtime, and exception details for issue reports
- **Persistent settings**: Compression options, interface language, theme, automatic updates, and the last file list are saved automatically

## Tech Stack

- **Framework**: .NET 10 + WPF (custom control templates, no third-party UI library)
- **Image Processing**: [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp)
- **EXIF Reading**: [MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet)
- **MVVM**: [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)
- **Native Compression**: imagequant, MozJPEG, oxipng (all optional)

## Screenshot

![ImageMinify 3.1.0 desktop workspace in dark mode](Assets/screenshot-v3.1.0-en.png)

## Latest Release

**v3.1.0** adds a collapsible task sidebar, a dedicated compression settings panel and searchable results. See [benchmarks and reproduction steps](docs/PERFORMANCE.md).

Get the latest version on [GitHub Releases](https://github.com/Moresyl/ImageMinify/releases/latest). NuGet still reports advisories for the image library. Use images from trusted sources.

## Installation

### Method 1: Download Executable

Run the [Windows x64 installer](https://github.com/Moresyl/ImageMinify/releases/latest/download/ImageMinify-win-Setup.exe) or extract the entire [portable archive](https://github.com/Moresyl/ImageMinify/releases/latest/download/ImageMinify-win-Portable.zip) and open `ImageMinify.exe`. The release includes `SHA256SUMS.txt` for download verification.

### Method 2: Build from Source

**Prerequisites**:
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
# Clone the repository
git clone https://github.com/Moresyl/ImageMinify
cd ImageMinify

# Build the project
dotnet build -c Release

# Run the application
dotnet run -c Release
```

## Usage

1. **Add images**:
   - Drag files or folders straight into the window
   - Use Add images or Add folder, or press `Ctrl+V` after copying files in Explorer
   - Folders can optionally be walked recursively

2. **Pick a preset, or set it up yourself**:
   - Presets: Web, Social, Archive, Maximum compression
   - Manual: output format, quality, scaling, metadata handling
   - Or enter a target size in KB and let the engine find the quality

3. **Confirm where the output goes**:
   - Suffix (default, `_compressed`)
   - A `compressed` sub-folder
   - A chosen output folder
   - Overwrite the originals (irreversible — confirmed before the run starts)

4. **Start compressing**:
   - Click the up arrow or press `Ctrl+Enter` to start. Follow progress live or stop at any point
   - Each result row can open the file, reveal it in Explorer, or open the before/after view
   - Press `Ctrl+F` to search by name or filter for failures and missed size targets. CSV export includes the whole batch

| Shortcut | Action |
| --- | --- |
| `Ctrl+B` / `Ctrl+N` | Toggle sidebar / new task |
| `Ctrl+O` / `Ctrl+Shift+O` | Add images / add folder |
| `Ctrl+V` | Paste files or folders copied in Explorer |
| `Ctrl+,` / `Ctrl+Enter` | Open compression settings / start compression |
| `Ctrl+F` | Search results |

## Publishing

```bash
# Publish as self-contained executable
dotnet publish -c Release -r win-x64 --self-contained true
```

Output is located in `bin/Release/net10.0-windows/win-x64/publish/`.

## Project Structure

```
ImageMinify/
├── App.xaml(.cs)                 # Application entry
├── GlobalUsings.cs               # Global using declarations
├── ImageMinify.csproj            # Project file
├── Models/                       # Data models
│   ├── AppSettingsSnapshot.cs    # Persisted settings snapshot
│   ├── CompressionOptions.cs     # Everything one run needs
│   ├── CompressionPreset.cs      # Built-in presets
│   ├── CompressionProgress.cs    # Progress reports
│   ├── CompressionResult.cs      # Per-image result
│   ├── CompressionSummary.cs     # Batch statistics
│   ├── EngineCapabilities.cs     # Engine capabilities
│   ├── SourceItem.cs             # A queued file or folder
│   └── StatusSeverity.cs         # Status level
├── Services/                     # Business services
│   ├── ImageCompressor.cs        # Compression orchestrator
│   ├── IFormatEncoder.cs         # Format encoder interface
│   ├── JpegCompressor.cs         # JPEG encoding + MozJPEG
│   ├── PngCompressor.cs          # PNG quantisation + oxipng
│   ├── WebpCompressor.cs         # WebP encoding
│   ├── BmpPassthroughEncoder.cs  # BMP passthrough
│   ├── ExifService.cs            # EXIF keep / reduce / strip
│   ├── ThemeService.cs           # Light and dark themes
│   └── SettingsService.cs        # Settings persistence
├── ViewModels/                   # View models (MVVM)
│   └── MainViewModel.cs          # Main view model
├── Views/                        # Views
│   └── MainWindow.xaml(.cs)      # Main window
├── Controls/                     # Custom-drawn controls
│   ├── ComparisonSurface.cs      # Before/after stage (wipe, zoom, pan)
│   └── ComparisonGeometry.cs     # Its geometry, kept unit-testable
├── Themes/                       # Palettes, control templates, icons
├── Helpers/                      # Utilities
├── Interop/                      # Win32 calls (window frame, etc.)
└── tests/                        # Unit tests
```

## Contributing

Contributions are welcome! Please see the [Contributing Guide](CONTRIBUTING.md) for details.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Acknowledgements

- [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp) - Cross-platform image processing
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) - MVVM toolkit
- [MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet) - Image metadata reading
- [imagequant](https://github.com/ImageOptim/libimagequant) / [MozJPEG](https://github.com/mozilla/mozjpeg) / [oxipng](https://github.com/shssoichiro/oxipng) - Optional native compression acceleration
