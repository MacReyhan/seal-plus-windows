# Sidecar tools

Seal Plus does not reimplement downloading; it drives these command-line tools:

| File | Purpose | License |
|---|---|---|
| `yt-dlp.exe` | Fetches metadata and downloads media | [Unlicense](https://github.com/yt-dlp/yt-dlp/blob/master/LICENSE) |
| `ffmpeg.exe` | Merges streams, converts audio, embeds artwork/subtitles | [LGPL/GPL](https://ffmpeg.org/legal.html) |
| `ffprobe.exe` | Media inspection used by FFmpeg and yt-dlp | [LGPL/GPL](https://ffmpeg.org/legal.html) |

The binaries are intentionally **not committed** to the repository (FFmpeg alone is over 200 MB).
Run the download script from the repository root:

```powershell
pwsh -File scripts/get-tools.ps1
```

Expected layout:

```
tools/
├── yt-dlp.exe
├── ffmpeg.exe
└── ffprobe.exe
```

At runtime the app resolves tools in this order:

1. explicit path from `%LOCALAPPDATA%\SealPlus\settings.json`
2. `<folder containing SealPlus.exe>\tools`
3. `<repo>\tools` (walking up from a development build)
4. the system `PATH`

`scripts/publish.ps1` copies this folder into the published app so a published build is
self-contained.
