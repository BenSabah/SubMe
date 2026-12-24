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
- **Smart language filtering** — automatically searches your **Windows UI language + English** (or a custom comma-separated list in Settings).
- **Direct download beside your video** — selecting a result enables **Download**, saving `<video-name>.<lang>.<ext>` into the same folder as the dropped file.
- **Secure credential storage** — encrypts your API key and optional password with Windows DPAPI in `HKCU\Software\NextHex\SubMe`.

## Setup

1. Create a free REST API key on [opensubtitles.com](https://www.opensubtitles.com/) (API Consumers).
2. Launch `SubMe` and click **Settings**.
3. Enter your **API Key** (and optional **Username / Password** for authenticated downloads and higher daily quota).
4. Click **Test Connection**, then **Save**.

## Build from Source

Requires the **.NET 10 SDK** on Windows.

```powershell
dotnet build SubMe.csproj -c Release
```

Output executable:

```text
bin\Release\net10.0-windows\SubMe.exe
```

## Releases

Tagged releases (`v*`) are built automatically via GitHub Actions (`.github/workflows/release.yml`) and published to the Releases page.
