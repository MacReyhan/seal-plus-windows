# AGENTS.md

Guidance for contributors and AI agents working on **Seal Plus for Windows**. The user-facing
documentation lives in [README.md](README.md); keep product/usage content there and engineering
detail here.

## What this is

A native Windows desktop front end for [yt-dlp](https://github.com/yt-dlp/yt-dlp), modeled on the
Android app [Seal Plus](https://github.com/MaheshTechnicals/Sealplus). The app fetches metadata,
presents a curated quality list, and runs downloads through bundled `yt-dlp.exe` / `ffmpeg.exe`
sidecars.

Status: functional MVP — URL input, metadata, video/audio quality picker, live queue with progress,
cancel/retry/remove, history, and settings.

## Non-negotiable constraints

- **Stack:** C# / .NET 10 / WinUI 3 (Windows App SDK). Do not migrate to WPF, Avalonia, MAUI, etc.
- **Platform:** Windows **x64 only**. The solution maps every configuration to `x64`.
- **Unpackaged:** `WindowsPackageType=None`. No MSIX, no `Package.appxmanifest`, no
  `ApplicationData.Current` APIs. Store user data under `%LOCALAPPDATA%\SealPlus`.
- **Self-contained runtime:** `WindowsAppSDKSelfContained=true`. Day-to-day builds set
  `SelfContained=false`; the publish script overrides it to `true`.
- **No MVVM/DI frameworks.** `ObservableObject`, `RelayCommand`, `AsyncRelayCommand` and
  `AppServices` are hand-rolled on purpose. Do not add CommunityToolkit.Mvvm, Prism, Autofac, etc.
- **Two package references only:** `Microsoft.WindowsAppSDK` and `Microsoft.Windows.SDK.BuildTools`.
  Adding a NuGet dependency needs a very good reason.
- **One theme dictionary:** `src/SealPlus/Themes/Theme.xaml`, merged in `App.xaml`. Put new brushes
  and styles there instead of scattering resources across pages.
- **License:** GPL-3.0 (see `LICENSE`). Do not relicense or vendor incompatibly licensed code.
- **Do not commit binaries:** `tools/*.exe` and build/publish output are gitignored. Use
  `scripts/get-tools.ps1` to populate `tools/`.

## Repository map

```text
SealPlus.sln                     classic solution, all configs -> x64
scripts/
  get-tools.ps1                  downloads yt-dlp + FFmpeg essentials into tools/
  publish.ps1                    self-contained publish to publish\win-x64
  installer.iss                  Inno Setup 6 installer definition
  build-release.ps1              publish + portable zip + installer + checksums
src/SealPlus/
  SealPlus.csproj                WinUI 3 project + publish copy targets
  App.xaml(.cs)                  merges Theme.xaml, dark theme, composition startup
  MainWindow.xaml(.cs)           custom title bar + NavigationView shell + Frame
  Views/                         HomePage, DownloadsPage, HistoryPage, SettingsPage
  ViewModels/                    one per page + ObservableObject + Commands
  Services/                      AppServices, ToolService, YtDlpService, DownloadManager,
                                 SettingsService, HistoryService, ProcessRunner, ImageLoader,
                                 DialogService, AppLog
  Models/                        MediaInfo (MediaFormat, QualityOption), DownloadTask,
                                 HistoryEntry, AppSettings
  Converters/Converters.cs       BoolToVis, inverse/format converters
  Util/Format.cs                 bytes/duration/count formatting
  Themes/Theme.xaml              colors, brushes, control templates, keyed styles
  Assets/app.ico                 window/taskbar icon
docs/                            README screenshots
dist/                            release artifacts (gitignored)
tools/                           yt-dlp.exe, ffmpeg.exe, ffprobe.exe (gitignored)
```

## Commands

Run from the repository root in PowerShell 7 (`pwsh`):

```powershell
# Sidecars (skip existing unless -Force)
pwsh -File scripts/get-tools.ps1
pwsh -File scripts/get-tools.ps1 -Force

# Build
dotnet build SealPlus.sln -c Debug

# Run
src\SealPlus\bin\x64\Debug\net10.0-windows10.0.19041.0\win-x64\SealPlus.exe

# Publish (self-contained, ~450-500 MB)
pwsh -File scripts/publish.ps1
pwsh -File scripts/publish.ps1 -Output C:\Apps\SealPlus
pwsh -File scripts/publish.ps1 -FrameworkDependent

# Release artifacts (publish + portable zip + installer + SHA256SUMS.txt)
pwsh -File scripts/build-release.ps1
pwsh -File scripts/build-release.ps1 -Version 1.0.1
pwsh -File scripts/build-release.ps1 -SkipPublish -SkipPortable
```

Logs: `%LOCALAPPDATA%\SealPlus\logs\app.log`. Settings and history live beside them as JSON.

**Definition of done for a change:** `dotnet build SealPlus.sln -c Debug` reports **0 warnings and
0 errors**, the affected flow is exercised in the running app, and a publish still contains
`SealPlus.exe`, `SealPlus.pri`, and `tools\{yt-dlp,ffmpeg,ffprobe}.exe`.

## Architecture

`App.OnLaunched` calls `AppServices.Initialize()`, which constructs the services once:

```text
Views (XAML, code-behind Click handlers where needed)
  └── ViewModels (ObservableObject + commands)
        └── AppServices (static composition root)
              ├── SettingsService    settings.json, change event
              ├── ToolService        resolves yt-dlp / ffmpeg paths
              ├── HistoryService     history.json
              ├── YtDlpService       metadata via `yt-dlp --dump-single-json`
              ├── DownloadManager    queue, concurrency, args, progress parsing, cancel
              ├── ProcessRunner      async stdout/stderr pump, process-tree kill
              ├── ImageLoader        UI-thread BitmapImage creation
              ├── DialogService      file/folder pickers, message dialogs
              └── AppLog             rolling app.log
```

- Pages own their `ViewModel` (`public HomeViewModel ViewModel { get; } = new();`) and set
  `DataContext` in the constructor.
- `MainWindow` navigates by string tag (`home`, `downloads`, `history`, `settings`) through a
  `Frame`. Add a page to both `NavigationView` menu items and the `_pages` dictionary.
- Pages that subscribe to long-lived service events must attach in `OnNavigatedTo` and detach in
  `OnNavigatedFrom` (see `HistoryPage`, `DownloadsViewModel`) to avoid leaks.

### Download pipeline

1. `YtDlpService` runs `yt-dlp --dump-single-json --no-playlist` for metadata.
2. `MediaInfo.BuildVideoOptions()` / `BuildAudioOptions()` collapse formats into one row per
   resolution/bitrate; `HomeViewModel.BuildFormatExpression()` turns the selection into `-f`.
   - Video-only streams are merged: `"{videoId}+{audioSelector}/{videoId}"`.
   - For MP4, audio prefers `ba[ext=m4a]/ba` to avoid Opus-in-MP4; otherwise `ba`.
   - "Best available" uses `bv*+ba/b`.
3. `DownloadManager` queues `DownloadTask`s, runs at most `MaxConcurrent`, and builds args
   (`--no-playlist`, `--windows-filenames`, container/audio options, cookies, extra args).
4. Progress is machine-readable via custom tokens:
   - `download:SEALPROG|status|downloaded|total|speed|eta|...`
   - `after_move:SEALFILE|%(filepath)s` → final path for history/open/reveal.
5. Cancel kills the whole process tree (so FFmpeg children do not keep writing). Multi-stream
   downloads flip back to `Processing` between passes instead of looking like a restart.
6. On success the task is written to history and removed from the active queue.

### Tool resolution

`ToolService` looks for `yt-dlp` / `ffmpeg` in this order:

1. explicit path from Settings (`YtDlpPathOverride`, `FfmpegPathOverride`);
2. `<app dir>\tools`;
3. a `tools` folder found by walking up to 8 levels from the app directory (covers dev builds);
4. `PATH`.

## Code conventions

- File-scoped namespaces, nullable enabled, implicit usings, `sealed` classes unless inheritance is
  needed, records for immutable UI values (`QualityOption`).
- ViewModels derive from `ObservableObject` and use `Set(ref field, value)`; raise dependent
  properties manually (e.g. `Raise(nameof(IsVideoMode))`).
- Commands are `RelayCommand` / `AsyncRelayCommand`; call `RaiseCanExecuteChanged()` when inputs
  change. Use `async void` only for event handlers.
- Keep `ConfigureAwait` off UI-bound code; marshal to the UI thread where required.
- UI text is English, sentence case. Sizes/durations go through `Util.Format`.
- XAML: reference brushes/styles with `{StaticResource ...}` from `Theme.xaml`; page-specific
  templates stay in the page. Cards use 12-16 px corner radii and the existing surface brushes.
- Prefer code-behind `Click` handlers over `x:Bind` inside templates where namescope lookup would
  fail.

## WinUI 3 gotchas (learned the hard way)

**Visual states**

- `ToggleButton` in WinUI 3 uses a **single `CommonStates` group**. Unchecked is `Normal`; checked
  states are `Checked`, `CheckedPointerOver`, `CheckedPressed`, `CheckedDisabled`. There is **no
  `CheckStates` group and no `Unchecked` state** — defining one silently does nothing, and a checked
  background will never clear.
- `ListViewItem` also uses one `CommonStates` group: `Normal`, `PointerOver`, `Pressed`, `Selected`,
  `PointerOverSelected`, `PressedSelected`, `Disabled`.
- WinUI does not auto-reset properties when a state has no setter. Set every state-dependent
  property in **every** state (`Normal` must reset hover/selection overlays to `0`).
- Prefer `VisualState.Setters` over `Storyboard` animations for these overlays. A completed
  storyboard holds its value (`FillBehavior.HoldEnd`) and can override later setters; storyboards
  also are not cleared automatically when leaving a state.
- Opaque row cards hide a `ListViewItem`'s built-in selection fill, so the selection highlight must
  be a `Border` drawn **after** the `ContentPresenter` (see `PlainListViewItemStyle`).

**Bindings and automation**

- Style setters cannot use `{Binding}` in WinUI 3. To give list items readable automation names,
  handle `ContainerContentChanging` and call `AutomationProperties.SetName(args.ItemContainer, …)`.
- `IsChecked` on the Video/Audio pills is `Mode=OneWay`; the click handlers update the ViewModel and
  then set both pills explicitly to keep them mutually exclusive.
- `ListView` virtualizes: UI Automation only sees realized items. Match quality rows by their
  automation name (`"2160p60, 60fps • MP4"`), not by index.

**Threading and images**

- `BitmapImage` must be created on the UI thread; building one on a background thread throws a
  COMException. Use `ImageLoader`.

**Publish**

- `dotnet publish` does not copy the WinUI `.xbf` files or `SealPlus.pri`; the
  `CopyXamlArtifactsOnPublish` target in `SealPlus.csproj` handles that.
- Sidecars are copied to `tools\` in the publish output by `CopySidecarsOnPublish`; they are not
  copied on normal builds because `ToolService` walks up to the repo `tools` folder.
- Use the classic `SealPlus.sln`. A `.slnx` did not map `Any CPU` to the project's `x64` platform
  correctly.

## Testing and verification

Manual E2E (network required):

- Video: `https://www.youtube.com/watch?v=aqz-KE-bpKQ` (Big Buck Bunny, multi-resolution).
- Direct file: `https://download.samplelib.com/mp4/sample-10s.mp4`.
- Dead test URL (do not use): `https://www.youtube.com/watch?v=BaW_jenozKc`.

Check: metadata + thumbnail render; both mode pills highlight exclusively; quality rows highlight
on selection and the footer summary updates; download shows live progress/speed/ETA; cancel stops
the process tree; output container is as configured (`ffprobe` confirms streams); history persists
across restarts; settings survive restarts.

UI Automation tips (agent harness):

- Run UIA scripts with **Windows PowerShell 5.1**
  (`C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe`); `System.Windows.Automation` is not
  available in `pwsh`.
- `SetForegroundWindow` is blocked in this environment. Bring the window forward with
  `SetWindowPos(hwnd, HWND_TOPMOST, …)` and capture with
  `DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS=9, …)` + `CopyFromScreen`.
- Prefer UIA patterns (`SelectionItemPattern.Select`, `TogglePattern.Toggle`, `ValuePattern.SetValue`)
  over synthetic mouse/keyboard input.
- Clean up any throwaway capture/verification scripts; do not add them to the repo.

## Release process

1. Make sure `tools\` has the three sidecars and the tree is clean.
2. Build the artifacts (defaults to version `1.0.0`):

   ```powershell
   pwsh -File scripts/build-release.ps1 -Version 1.0.0
   ```

   This produces in `dist\`:
   - `SealPlus-<version>-setup.exe` — Inno Setup installer, per-user by default, no admin needed;
   - `SealPlus-<version>-win-x64-portable.zip` — published folder with `tools\` inside;
   - `SHA256SUMS.txt`.

3. Smoke-test the installer quietly against a throwaway folder, then remove it:

   ```powershell
   $dir = "$env:TEMP\SealPlusInstallTest"
   Start-Process dist\SealPlus-1.0.0-setup.exe -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$dir`"" -Wait
   Test-Path "$dir\SealPlus.exe", "$dir\tools\yt-dlp.exe", "$dir\unins000.exe"
   Start-Process "$dir\unins000.exe" -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART" -Wait
   ```

   The installer is compiled with `PrivilegesRequired=lowest`, so this does not prompt for UAC.
   Uninstalling must leave `%LOCALAPPDATA%\SealPlus` (settings/history/logs) untouched.

4. Tag and publish the GitHub release, uploading every artifact (the tag is created by
   `gh release create`):

   ```powershell
   gh release create v1.0.0 `
     dist\SealPlus-1.0.0-setup.exe `
     dist\SealPlus-1.0.0-win-x64-portable.zip `
     dist\SHA256SUMS.txt `
     --title "Seal Plus 1.0.0" --notes-file RELEASE_NOTES.md
   ```

5. Keep the download links and version numbers in `README.md` in sync with the release.

Installer details live in `scripts/installer.iss`: it installs to `{autopf}\Seal Plus` (per-user
under `%LOCALAPPDATA%\Programs` by default), creates Start Menu and optional desktop shortcuts,
registers an uninstaller, and does not delete user data.

## Common tasks

**Add a setting**

1. Add the property (and default) to `Models/AppSettings.cs`.
2. Expose it on `SettingsViewModel` with `Set(...)`; persist via `SettingsService.Save()` as the
   other properties do.
3. Add the row to `Views/SettingsPage.xaml` (use existing `CardBorderStyle` rows and ToggleSwitch /
   ComboBox patterns).
4. Use it where needed (e.g. `DownloadManager.BuildArguments`), and mention it in `README.md` if it
   is user-visible.

**Change the quality list**

- Grouping/labels/sizes: `Models/MediaInfo.cs` (`BuildVideoOptions`, `BuildAudioOptions`).
- yt-dlp selector: `ViewModels/HomeViewModel.cs` (`BuildFormatExpression`).
- Keep the MP4/AAC rule unless you also verify playback in Windows Media Player.

**Add a page**

1. Create `Views/XxxPage.xaml(.cs)` with a `XxxViewModel`.
2. Add a `NavigationViewItem` with a `Tag` in `MainWindow.xaml`.
3. Map the tag in `MainWindow._pages`.
4. Attach/detach service events in `OnNavigatedTo` / `OnNavigatedFrom`.

**Adjust the look**

- Colors/brushes at the top of `Themes/Theme.xaml`; control templates and keyed styles below.
- Keep the dark theme and the purple accent; the visual target is the Seal Plus Android app.

## Non-goals

- Playlists/channels (metadata and downloads use `--no-playlist`).
- Multiple windows or background/tray operation.
- Automatic yt-dlp self-update (users can replace `tools\yt-dlp.exe`).
- Non-Windows or ARM targets.
- Bundling a media player or converter UI.

## Licensing

The project is GPL-3.0. `yt-dlp` is Unlicense/CC0; FFmpeg builds from gyan.dev are GPL. Keep
license notices intact and do not add dependencies with incompatible terms.
