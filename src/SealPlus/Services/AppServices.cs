namespace SealPlus.Services;

/// <summary>Very small composition root. Keeps the app dependency-free without a DI container.</summary>
public static class AppServices
{
    private static bool _initialized;

    public static SettingsService Settings { get; private set; } = null!;
    public static ToolService Tools { get; private set; } = null!;
    public static HistoryService History { get; private set; } = null!;
    public static YtDlpService YtDlp { get; private set; } = null!;
    public static DownloadManager Downloads { get; private set; } = null!;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        AppLog.Write("Seal Plus starting");

        Settings = new SettingsService();
        Settings.Load();

        Tools = new ToolService(Settings);
        History = new HistoryService();
        History.Load();

        YtDlp = new YtDlpService(Tools, Settings);
        Downloads = new DownloadManager(Settings, Tools, YtDlp, History);

        Settings.Changed += (_, _) => Tools.Refresh();
    }
}
