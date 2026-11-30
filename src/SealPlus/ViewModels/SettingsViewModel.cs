using System.Reflection;
using SealPlus.Models;
using SealPlus.Services;

namespace SealPlus.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private static readonly string[] AudioQualityValues = ["0", "2", "5", "7"];
    private static readonly string[] AudioQualityLabels = ["Best (VBR)", "High", "Medium", "Low"];

    public SettingsViewModel()
    {
        BrowseFolderCommand = new AsyncRelayCommand(BrowseFolderAsync);
        BrowseCookieFileCommand = new AsyncRelayCommand(BrowseCookieFileAsync);
        OpenFolderCommand = new RelayCommand(() => DialogService.OpenPath(Settings.DownloadDirectory));
        OpenToolsFolderCommand = new RelayCommand(OpenToolsFolder);
        OpenLogFolderCommand = new RelayCommand(AppLog.OpenLogFolder);
        RefreshToolsCommand = new AsyncRelayCommand(RefreshToolsAsync);
        ResetDefaultsCommand = new RelayCommand(ResetDefaults);
        _ = RefreshToolsAsync();
    }

    private static AppSettings Settings => AppServices.Settings.Current;

    public AsyncRelayCommand BrowseFolderCommand { get; }
    public AsyncRelayCommand BrowseCookieFileCommand { get; }
    public RelayCommand OpenFolderCommand { get; }
    public RelayCommand OpenToolsFolderCommand { get; }
    public RelayCommand OpenLogFolderCommand { get; }
    public AsyncRelayCommand RefreshToolsCommand { get; }
    public RelayCommand ResetDefaultsCommand { get; }

    public IReadOnlyList<string> VideoContainers => Settings.VideoContainers;
    public IReadOnlyList<string> AudioFormats => Settings.AudioFormats;
    public IReadOnlyList<string> Browsers => Settings.Browsers;
    public IReadOnlyList<string> AudioQualityLabelsList => AudioQualityLabels;
    public IReadOnlyList<string> CookieModeLabels { get; } = ["No cookies", "From browser", "Cookie file (Netscape)"];

    public string AppVersion
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return version is null ? "1.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
        }
    }

    // ---------------- Download location ----------------
    public string DownloadDirectory
    {
        get => Settings.DownloadDirectory;
        set
        {
            if (Settings.DownloadDirectory == value) return;
            Settings.DownloadDirectory = value;
            Save();
            Raise();
        }
    }

    // ---------------- Concurrency ----------------
    public double MaxConcurrent
    {
        get => Settings.MaxConcurrent;
        set
        {
            var v = (int)Math.Round(value);
            if (Settings.MaxConcurrent == v) return;
            Settings.MaxConcurrent = Math.Clamp(v, 1, 6);
            Save();
            Raise();
            Raise(nameof(MaxConcurrentText));
        }
    }

    public string MaxConcurrentText => $"{Settings.MaxConcurrent} at a time";

    // ---------------- Video ----------------
    public string VideoContainer
    {
        get => Settings.VideoContainer;
        set
        {
            if (Settings.VideoContainer == value || string.IsNullOrEmpty(value)) return;
            Settings.VideoContainer = value;
            Save();
            Raise();
        }
    }

    public bool EmbedMetadata
    {
        get => Settings.EmbedMetadata;
        set { if (Settings.EmbedMetadata == value) return; Settings.EmbedMetadata = value; Save(); Raise(); }
    }

    public bool EmbedThumbnail
    {
        get => Settings.EmbedThumbnail;
        set { if (Settings.EmbedThumbnail == value) return; Settings.EmbedThumbnail = value; Save(); Raise(); }
    }

    public bool EmbedSubtitles
    {
        get => Settings.EmbedSubtitles;
        set { if (Settings.EmbedSubtitles == value) return; Settings.EmbedSubtitles = value; Save(); Raise(); }
    }

    public bool OpenFolderWhenDone
    {
        get => Settings.OpenFolderWhenDone;
        set { if (Settings.OpenFolderWhenDone == value) return; Settings.OpenFolderWhenDone = value; Save(); Raise(); }
    }

    // ---------------- Audio ----------------
    public string AudioFormat
    {
        get => Settings.AudioFormat;
        set
        {
            if (Settings.AudioFormat == value || string.IsNullOrEmpty(value)) return;
            Settings.AudioFormat = value;
            Save();
            Raise();
        }
    }

    public int AudioQualityIndex
    {
        get => Math.Max(0, Array.IndexOf(AudioQualityValues, Settings.AudioQuality));
        set
        {
            if (value < 0 || value >= AudioQualityValues.Length) return;
            if (Settings.AudioQuality == AudioQualityValues[value]) return;
            Settings.AudioQuality = AudioQualityValues[value];
            Save();
            Raise();
        }
    }

    // ---------------- Cookies ----------------
    public int CookieModeIndex
    {
        get => (int)Settings.CookieMode;
        set
        {
            var mode = (CookieMode)Math.Clamp(value, 0, 2);
            if (Settings.CookieMode == mode) return;
            Settings.CookieMode = mode;
            Save();
            Raise();
            Raise(nameof(ShowBrowserPicker));
            Raise(nameof(ShowCookieFile));
        }
    }

    public bool ShowBrowserPicker => Settings.CookieMode == CookieMode.Browser;
    public bool ShowCookieFile => Settings.CookieMode == CookieMode.File;

    public string CookieBrowser
    {
        get => Settings.CookieBrowser;
        set
        {
            if (Settings.CookieBrowser == value || string.IsNullOrEmpty(value)) return;
            Settings.CookieBrowser = value;
            Save();
            Raise();
        }
    }

    public string CookieFile
    {
        get => Settings.CookieFile;
        set
        {
            if (Settings.CookieFile == value) return;
            Settings.CookieFile = value;
            Save();
            Raise();
        }
    }

    // ---------------- Advanced ----------------
    public string ExtraArgs
    {
        get => Settings.ExtraArgs;
        set
        {
            if (Settings.ExtraArgs == value) return;
            Settings.ExtraArgs = value ?? "";
            Save();
            Raise();
        }
    }

    private string _toolsStatus = "Checking…";
    public string ToolsStatus
    {
        get => _toolsStatus;
        private set => Set(ref _toolsStatus, value);
    }

    private string _ytDlpVersion = "";
    public string YtDlpVersion
    {
        get => _ytDlpVersion;
        private set => Set(ref _ytDlpVersion, value);
    }

    private string _ffmpegVersion = "";
    public string FfmpegVersion
    {
        get => _ffmpegVersion;
        private set => Set(ref _ffmpegVersion, value);
    }

    private void Save() => AppServices.Settings.Save();

    private async Task BrowseFolderAsync()
    {
        var path = await DialogService.PickFolderAsync();
        if (!string.IsNullOrWhiteSpace(path)) DownloadDirectory = path;
    }

    private async Task BrowseCookieFileAsync()
    {
        var path = await DialogService.PickFileAsync(".txt");
        if (!string.IsNullOrWhiteSpace(path)) CookieFile = path;
    }

    private void OpenToolsFolder()
    {
        var dir = AppServices.Tools.ToolsDirectory;
        if (string.IsNullOrWhiteSpace(dir))
        {
            _ = DialogService.ShowMessageAsync("Tools folder",
                "No tools folder was found. Create a folder named 'tools' next to SealPlus.exe and put yt-dlp.exe and ffmpeg.exe inside it.");
            return;
        }

        DialogService.OpenPath(dir);
    }

    private async Task RefreshToolsAsync()
    {
        AppServices.Tools.Refresh();
        ToolsStatus = AppServices.Tools.StatusSummary;

        YtDlpVersion = AppServices.Tools.HasYtDlp
            ? $"yt-dlp {await AppServices.YtDlp.GetVersionAsync() ?? "(unknown version)"}"
            : "yt-dlp not found";

        FfmpegVersion = AppServices.Tools.HasFfmpeg ? "ffmpeg detected" : "ffmpeg not found — merging and audio conversion will fail";
    }

    private void ResetDefaults()
    {
        var defaults = new AppSettings();
        var current = Settings;

        current.VideoContainer = defaults.VideoContainer;
        current.AudioFormat = defaults.AudioFormat;
        current.AudioQuality = defaults.AudioQuality;
        current.EmbedMetadata = defaults.EmbedMetadata;
        current.EmbedThumbnail = defaults.EmbedThumbnail;
        current.EmbedSubtitles = defaults.EmbedSubtitles;
        current.OpenFolderWhenDone = defaults.OpenFolderWhenDone;
        current.MaxConcurrent = defaults.MaxConcurrent;
        current.CookieMode = defaults.CookieMode;
        current.ExtraArgs = defaults.ExtraArgs;

        Save();
        Raise(nameof(VideoContainer));
        Raise(nameof(AudioFormat));
        Raise(nameof(AudioQualityIndex));
        Raise(nameof(EmbedMetadata));
        Raise(nameof(EmbedThumbnail));
        Raise(nameof(EmbedSubtitles));
        Raise(nameof(OpenFolderWhenDone));
        Raise(nameof(MaxConcurrent));
        Raise(nameof(MaxConcurrentText));
        Raise(nameof(CookieModeIndex));
        Raise(nameof(ExtraArgs));
        Raise(nameof(ShowBrowserPicker));
        Raise(nameof(ShowCookieFile));
    }
}
