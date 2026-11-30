# Builds the release artifacts for Seal Plus:
#   1. a self-contained publish (unless -SkipPublish)
#   2. a portable zip
#   3. an Inno Setup installer
#   4. dist\SHA256SUMS.txt
#
#   pwsh -File scripts/build-release.ps1
#   pwsh -File scripts/build-release.ps1 -Version 1.0.1
#   pwsh -File scripts/build-release.ps1 -SkipPublish -SkipPortable
#
# Requires Inno Setup 6 (https://jrsoftware.org/isinfo.php). The publish folder
# must contain tools\yt-dlp.exe, tools\ffmpeg.exe and tools\ffprobe.exe.

param(
    [string]$Version = "1.0.0",
    [string]$Runtime = "win-x64",
    [switch]$SkipPublish,
    [switch]$SkipPortable
)

$ErrorActionPreference = "Stop"

if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version must look like 1.0.0 (got '$Version')."
}

$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root "dist"
$publishDir = Join-Path $root "publish\$Runtime"

New-Item -ItemType Directory -Force -Path $dist | Out-Null

# ---------------------------------------------------------------- publish
if (-not $SkipPublish) {
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot "publish.ps1") -Runtime $Runtime
    if ($LASTEXITCODE -ne 0) { throw "publish.ps1 failed with exit code $LASTEXITCODE." }
}

foreach ($required in @("SealPlus.exe", "SealPlus.pri", "tools\yt-dlp.exe", "tools\ffmpeg.exe", "tools\ffprobe.exe")) {
    if (-not (Test-Path (Join-Path $publishDir $required))) {
        throw "Publish is incomplete: missing $required. Run scripts\publish.ps1 first."
    }
}

# ---------------------------------------------------------------- portable zip
$zip = Join-Path $dist "SealPlus-$Version-$Runtime-portable.zip"
if (-not $SkipPortable) {
    if (Test-Path $zip) { Remove-Item $zip -Force }

    Write-Host "Zipping portable build -> $zip"

    # Archive the publish folder under a versioned top-level directory so unzipping
    # does not spray hundreds of files into the user's Downloads folder. Renaming
    # is instant; the folder is restored in finally.
    $publishRoot = Join-Path $root "publish"
    $folderName = "SealPlus-$Version-$Runtime"
    $folderPath = Join-Path $publishRoot $folderName
    $renamed = $false

    if (Test-Path $folderPath) { Remove-Item $folderPath -Recurse -Force }
    if ($Runtime -ne $folderName) {
        Rename-Item -Path (Join-Path $publishRoot $Runtime) -NewName $folderName
        $renamed = $true
    }

    try {
        & tar.exe -a -c -f $zip -C $publishRoot $folderName
        if ($LASTEXITCODE -ne 0) { throw "Failed to create the portable zip." }
    }
    finally {
        if ($renamed) {
            Rename-Item -Path $folderPath -NewName $Runtime
        }
    }
}

# ---------------------------------------------------------------- installer
$iscc = (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (-not $iscc) {
    $iscc = @(
        (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
        (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
        (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $iscc) {
    throw "Inno Setup 6 was not found. Install it with: winget install JRSoftware.InnoSetup"
}

Write-Host "Compiling installer with $iscc"
& $iscc "/DMyAppVersion=$Version" (Join-Path $PSScriptRoot "installer.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }

$setup = Join-Path $dist "SealPlus-$Version-setup.exe"
if (-not (Test-Path $setup)) { throw "Installer was not produced at $setup." }

# ---------------------------------------------------------------- checksums
$artifacts = @($setup)
if (-not $SkipPortable) { $artifacts += $zip }
$checksums = Join-Path $dist "SHA256SUMS.txt"
$artifacts |
    ForEach-Object { Get-FileHash -Algorithm SHA256 -Path $_ } |
    ForEach-Object { "{0}  {1}" -f $_.Hash.ToLowerInvariant(), (Split-Path -Leaf $_.Path) } |
    Set-Content -Path $checksums -Encoding ascii

Write-Host ""
Get-ChildItem $dist -File | Where-Object { $_.Name -like "*$Version*" -or $_.Name -eq "SHA256SUMS.txt" } |
    Select-Object Name, @{ Name = "MB"; Expression = { [math]::Round($_.Length / 1MB, 1) } } |
    Format-Table -AutoSize

Write-Host "Artifacts are in $dist"
