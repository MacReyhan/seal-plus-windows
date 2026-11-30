# Downloads the yt-dlp / FFmpeg / FFprobe binaries used by Seal Plus.
#
#   pwsh -File scripts/get-tools.ps1
#
# Existing files are left alone unless -Force is passed.

param(
    [string]$ToolsDir = (Join-Path (Split-Path -Parent $PSScriptRoot) "tools"),
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

New-Item -ItemType Directory -Force -Path $ToolsDir | Out-Null
$ToolsDir = (Resolve-Path $ToolsDir).Path

function Get-File([string]$Url, [string]$Destination) {
    if ((Test-Path $Destination) -and -not $Force) {
        Write-Host "skip   $(Split-Path -Leaf $Destination) (already present)"
        return
    }
    Write-Host "fetch  $Url"
    Invoke-WebRequest -Uri $Url -OutFile $Destination -UseBasicParsing
}

# ---------------------------------------------------------------- yt-dlp
$ytdlp = Join-Path $ToolsDir "yt-dlp.exe"
Get-File "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" $ytdlp

# ---------------------------------------------------------------- FFmpeg
$ffmpeg = Join-Path $ToolsDir "ffmpeg.exe"
$ffprobe = Join-Path $ToolsDir "ffprobe.exe"

if ((Test-Path $ffmpeg) -and (Test-Path $ffprobe) -and -not $Force) {
    Write-Host "skip   ffmpeg.exe / ffprobe.exe (already present)"
}
else {
    $zip = Join-Path ([System.IO.Path]::GetTempPath()) "sealplus-ffmpeg.zip"
    $extract = Join-Path ([System.IO.Path]::GetTempPath()) "sealplus-ffmpeg"

    if (Test-Path $zip) { Remove-Item $zip -Force }
    Write-Host "fetch  https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip"
    Invoke-WebRequest -Uri "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip" `
        -OutFile $zip -UseBasicParsing

    if (Test-Path $extract) { Remove-Item $extract -Recurse -Force }
    Write-Host "unzip  $zip"
    Expand-Archive -Path $zip -DestinationPath $extract -Force

    $bin = Get-ChildItem $extract -Recurse -Filter "ffmpeg.exe" |
        Select-Object -First 1 |
        ForEach-Object { $_.Directory.FullName }

    if (-not $bin) { throw "ffmpeg.exe was not found inside the downloaded archive." }

    Copy-Item (Join-Path $bin "ffmpeg.exe") $ffmpeg -Force
    Copy-Item (Join-Path $bin "ffprobe.exe") $ffprobe -Force

    Remove-Item $zip -Force
    Remove-Item $extract -Recurse -Force
}

Write-Host ""
Write-Host "Tools ready in ${ToolsDir}:"
Get-ChildItem $ToolsDir -Filter *.exe |
    Select-Object Name, @{ Name = "SizeMB"; Expression = { [math]::Round($_.Length / 1MB, 1) } } |
    Format-Table -AutoSize
