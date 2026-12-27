<p align="center">
  <img src="Assets/logo.png" alt="SubMe logo" />
</p>

<h1 align="center">SubMe</h1>

<p align="center">
  Lightweight Windows drag-and-drop subtitle downloader powered by the OpenSubtitles REST v1 API.
</p>

## Features

- **Drag & drop workflow** — opens as a clean empty screen; drop any supported video file (`.mkv`, `.mp4`, `.avi`, `.mov`, `.wmv`, `.flv`, `.webm`, `.m4v`, `.mpg`, `.mpeg`, `.ts`, `.vob`, `.ogv`, `.divx`, `.3gp`) to start searching immediately.
- **Exact hash matching** — computes the 64-bit OpenSubtitles movie hash asynchronously and falls back to filename search when no hash match exists.
- **Smart language ordering & multi-select** — automatically prioritizes your **Windows display & keyboard languages + English**, and orders search results with non-English subtitles first and English last.
- **Sortable results table** — shows language, match type (`Hash` / `Name`), subtitle/release name, hearing-impaired flag (`HI`), upload date, and download count; click any column header to sort.
- **Direct download beside your video** — select a subtitle to enable **Download**, optionally toggling **Rename as Video File** to match your video filename.
- **Secure credential storage** — encrypts optional OpenSubtitles username, password, and cached JWT Bearer token (with expiry check) using Windows DPAPI in `HKCU\Software\NextHex\SubMe`.

## Setup

1. Launch `SubMe` (official releases ship with a build-time injected OpenSubtitles API key — anonymous downloads get **5/day**).
2. *(Optional)* Open **Settings**, pick your preferred **Languages**, and enter your **OpenSubtitles.com Username & Password** to unlock **20/day** (free) or **1,000/day** (VIP).
3. Click **Connect** to verify login and check your daily quota, then **Save**.

## Build from Source

Requires the **.NET 10 SDK** on Windows.

1. Copy `.env.example` to `.env` and set `OPENSUBTITLES_API_KEY`.
2. Build in Release mode (MSBuild XOR-encodes the key from `.env` or the `OPENSUBTITLES_API_KEY` environment variable at compile time):

```powershell
dotnet build SubMe.csproj -c Release
```

Output executable:

```text
bin\Release\net10.0-windows\SubMe.exe
```

## Releases

Tagged releases (`v*`) are built automatically via GitHub Actions (`.github/workflows/release.yml`) using the `OPENSUBTITLES_API_KEY` repository secret and published to the Releases page.
