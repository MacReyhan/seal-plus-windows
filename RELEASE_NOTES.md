# Seal Plus for Windows 1.0.0

<p align="center">
  <img src="https://raw.githubusercontent.com/MacReyhan/seal-plus-windows/main/docs/home.png" alt="Seal Plus for Windows" width="720" />
</p>

The first public release: a native Windows front end for [yt-dlp](https://github.com/yt-dlp/yt-dlp),
inspired by the Android app [Seal Plus](https://github.com/MaheshTechnicals/Sealplus).

## Highlights

- **Metadata first** — title, author, duration, views, upload date, source and thumbnail before you
  download.
- **Curated quality list** — one row per resolution with fps, container and estimated size. Video
  only streams are merged with the best audio automatically; MP4 output prefers AAC audio.
- **Video and audio modes** — MP4/MKV video, or extract to MP3, M4A, Opus, FLAC or WAV.
- **Live queue** — configurable concurrency, real-time progress, speed and ETA, plus cancel, retry
  and remove. Cancelling kills the whole process tree.
- **History** — every finished download with open / reveal / remove actions, persisted between runs.
- **Settings** — download folder, concurrency, container, metadata / thumbnail / subtitle embedding,
  audio format and quality, browser or `cookies.txt` cookies, extra yt-dlp arguments and tool
  overrides.
- **Bundled tools** — `yt-dlp.exe`, `ffmpeg.exe` and `ffprobe.exe` are included; no system installs.

## Install

**Installer** — `SealPlus-1.0.0-setup.exe`

- Installs per-user by default under `%LOCALAPPDATA%\Programs\Seal Plus`; no admin rights required.
- Adds a Start Menu shortcut, an optional desktop shortcut and an uninstaller.
- Uninstalling keeps your settings, history and downloads.

**Portable** — `SealPlus-1.0.0-win-x64-portable.zip`

- Unzip anywhere, keep the `tools` folder next to `SealPlus.exe`, and run it.

The build is not code-signed, so SmartScreen may show a warning: choose **More info → Run anyway**.

## Requirements

- Windows 10 version 1809 (build 17763) or later, or Windows 11.
- x64. No .NET runtime or Windows App SDK install needed.

## Notes

- Playlists are disabled (`--no-playlist`); downloads are single video/audio items.
- Settings, history and logs live in `%LOCALAPPDATA%\SealPlus`.
- SHA-256 checksums are in `SHA256SUMS.txt`.
- Licensed under GPL-3.0. Downloading copyrighted material may violate a site's terms of service;
  use it for content you have the right to download.
