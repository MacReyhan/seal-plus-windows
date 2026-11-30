# Seal Plus for Windows

A native Windows desktop front end for [yt-dlp](https://github.com/yt-dlp/yt-dlp), inspired by the
Android app [Seal Plus](https://github.com/MaheshTechnicals/Sealplus). Paste a link, pick a quality,
and download video or audio from YouTube, Instagram, TikTok, X and 1000+ other sites.

Built with **C# / .NET 10 / WinUI 3** and the same dark, gradient-accented Material 3 look as the
Android original.

<p align="center">
  <img src="docs/home.png" alt="Home page with a fetched video" width="720" />
</p>

## Download

Grab the latest build from
[Releases](https://github.com/MacReyhan/seal-plus-windows/releases/latest):

- **Installer** — `SealPlus-1.0.0-setup.exe`. Installs per-user by default (no admin rights), adds
  a Start Menu shortcut and an uninstaller.
- **Portable** — `SealPlus-1.0.0-win-x64-portable.zip`. Unzip anywhere and run `SealPlus.exe`.

`v1.0.0` is the first public release. SHA-256 checksums are attached to the release.

## Features

- **Metadata first** — title, author, duration, views, upload date, source and thumbnail before you
  download anything.
- **Curated quality list** — one row per resolution with fps, container and estimated size. Video
  only streams are merged with the best audio automatically. For MP4 output the app prefers AAC
  audio so the result plays in Windows Media Player and on phones.
- **Audio mode** — extract to MP3, M4A, Opus, FLAC or WAV, with a quality preset.
- **Live queue** — configurable concurrency, real-time progress, speed and ETA, plus cancel, retry
  and remove.
- **History** — every finished download with open / reveal / remove actions, persisted between runs.
- **Settings** — download folder, concurrency, container, metadata / thumbnail / subtitle embedding,
  audio format and quality, cookies from a browser or a `cookies.txt` file, extra yt-dlp arguments,
  and tool overrides.
- **Bundled tools** — ships with `yt-dlp.exe`, `ffmpeg.exe` and `ffprobe.exe`; no system installs
  required.

<table>
  <tr>
    <td><img src="docs/settings.png" alt="Settings page" width="420" /></td>
    <td><img src="docs/history.png" alt="History page" width="420" /></td>
  </tr>
</table>

## Requirements

| | |
|---|---|
| OS | Windows 10 version 1809 (build 17763) or later, Windows 11 — **x64** |
| Runtime | None for the published build — the .NET runtime and Windows App SDK are bundled |

The app is **unpackaged** (`WindowsPackageType=None`): no MSIX installer, no separate Windows App
SDK runtime, no admin rights.

## Install and run

Seal Plus is portable and needs no MSIX or separate runtime.

**Installer (recommended):** run `SealPlus-1.0.0-setup.exe` and follow the wizard. It installs for
the current user under `%LOCALAPPDATA%\Programs\Seal Plus` by default, so no admin rights are
needed. Uninstalling leaves your settings, history and downloads in place.

**Portable:** unzip `SealPlus-1.0.0-win-x64-portable.zip`, keep the `tools` folder next to
`SealPlus.exe`, and run it. Settings and history are stored in your user profile, so the folder can
be moved or deleted without losing them.

If SmartScreen appears, choose **More info → Run anyway** — the build is not code-signed.

## How to use

1. **Paste a link** into the box on the Home page and press **Fetch** (Enter works too).
2. Choose **Video** or **Audio**.
3. Pick a quality row. The selected row gets an accent border and the summary appears next to the
   **Download** button.
4. Press **Download** — progress shows on the **Downloads** page, where you can cancel, retry or
   remove jobs.
5. Finished files are listed in **History** with open / reveal / remove actions.

Useful settings:

- **Download folder** and **concurrent downloads**.
- **Container** (`mp4` / `mkv`) and audio format/quality.
- **Cookies** from a browser or a `cookies.txt` file for private or age-restricted content.
- **Extra yt-dlp arguments** for anything the UI does not expose.
- **Tool overrides** if you want to use your own `yt-dlp.exe` / `ffmpeg.exe`.

## Where your data lives

| Data | Location |
|---|---|
| Settings | `%LOCALAPPDATA%\SealPlus\settings.json` |
| History | `%LOCALAPPDATA%\SealPlus\history.json` |
| Logs | `%LOCALAPPDATA%\SealPlus\logs\app.log` |
| Default downloads | `%USERPROFILE%\Videos\Seal Plus` |

Settings and history are plain JSON and can be edited or backed up directly.

## Troubleshooting

- **"yt-dlp not found" / downloads do not start** — make sure `tools\yt-dlp.exe`,
  `tools\ffmpeg.exe` and `tools\ffprobe.exe` exist next to `SealPlus.exe`, or point the app at them
  in **Settings → Tools**.
- **Private, age-restricted or login-only content** — export cookies from your browser or select a
  `cookies.txt` file in Settings.
- **A site does not work** — check that yt-dlp supports it, update the bundled `yt-dlp.exe`, or add
  extra arguments in Settings.
- **A download fails** — open `%LOCALAPPDATA%\SealPlus\logs\app.log` for the exact yt-dlp output.
- **Antivirus flags yt-dlp** — it is a well-known downloader that is sometimes flagged
  heuristically. Use the official binary from the yt-dlp releases page.

## Build from source

```powershell
pwsh -File scripts/get-tools.ps1
dotnet build SealPlus.sln -c Debug
```

Then run:

```text
src\SealPlus\bin\x64\Debug\net10.0-windows10.0.19041.0\win-x64\SealPlus.exe
```

For publishing, project structure, architecture, coding conventions and WinUI-specific gotchas, see
[AGENTS.md](AGENTS.md).

## Credits

- Inspired by [Seal Plus](https://github.com/MaheshTechnicals/Sealplus) and
  [Seal](https://github.com/JunkFood02/Seal).
- [yt-dlp](https://github.com/yt-dlp/yt-dlp) and [FFmpeg](https://ffmpeg.org/) do the heavy lifting.

## License

GPL-3.0. See [LICENSE](LICENSE).
