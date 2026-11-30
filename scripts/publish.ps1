# Builds a runnable Seal Plus folder.
#
#   pwsh -File scripts/publish.ps1
#   pwsh -File scripts/publish.ps1 -Output C:\Apps\SealPlus
#   pwsh -File scripts/publish.ps1 -FrameworkDependent
#
# By default the output is fully self-contained (bundles the .NET runtime and the
# Windows App SDK) and includes tools\yt-dlp.exe, ffmpeg.exe and ffprobe.exe.

param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Output = "",
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\SealPlus\SealPlus.csproj"

if (-not (Test-Path $project)) {
    throw "Project not found: $project"
}

if ([string]::IsNullOrWhiteSpace($Output)) {
    $Output = Join-Path $root "publish\$Runtime"
}

$Output = [System.IO.Path]::GetFullPath($Output)
New-Item -ItemType Directory -Force -Path $Output | Out-Null

$arguments = @(
    "publish", $project,
    "-c", $Configuration,
    "-r", $Runtime,
    "-p:Platform=x64",
    "-p:PublishDir=$Output\"
)

if (-not $FrameworkDependent) {
    $arguments += "-p:SelfContained=true"
}

Write-Host "Publishing $Configuration / $Runtime"
Write-Host "  -> $Output"
Write-Host ""

& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$required = @(
    "SealPlus.exe",
    "SealPlus.pri",
    "tools\yt-dlp.exe",
    "tools\ffmpeg.exe",
    "tools\ffprobe.exe"
)

$missing = @()
foreach ($item in $required) {
    if (-not (Test-Path (Join-Path $Output $item))) { $missing += $item }
}

if ($missing.Count -gt 0) {
    throw "Publish finished but these files are missing: $($missing -join ', ')"
}

$size = (Get-ChildItem $Output -Recurse -File | Measure-Object -Property Length -Sum).Sum
Write-Host ""
Write-Host ("Done: {0:N0} MB in {1}" -f ($size / 1MB), $Output)
Write-Host "Run:  $(Join-Path $Output 'SealPlus.exe')"
