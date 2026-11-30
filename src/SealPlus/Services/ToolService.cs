using System.IO;

namespace SealPlus.Services;

/// <summary>
/// Locates the bundled yt-dlp.exe and ffmpeg.exe. Search order:
///   1. explicit path from settings
///   2. &lt;app dir&gt;/tools
///   3. a "tools" folder found by walking up from the app directory (dev builds)
///   4. the system PATH
/// </summary>
public sealed class ToolService
{
    private readonly SettingsService _settings;

    public ToolService(SettingsService settings)
    {
        _settings = settings;
        Refresh();
    }

    public string? YtDlpPath { get; private set; }
    public string? FfmpegPath { get; private set; }
    public string? FfmpegDirectory { get; private set; }
    public string? ToolsDirectory { get; private set; }

    public bool HasYtDlp => YtDlpPath is not null;
    public bool HasFfmpeg => FfmpegPath is not null;

    public string StatusSummary => HasYtDlp
        ? (HasFfmpeg ? "yt-dlp and ffmpeg ready" : "yt-dlp ready • ffmpeg missing")
        : "yt-dlp not found";

    public void Refresh()
    {
        var dirs = CandidateToolDirectories().ToList();

        YtDlpPath = Resolve(_settings.Current.YtDlpPathOverride, "yt-dlp.exe", dirs);
        FfmpegPath = Resolve(_settings.Current.FfmpegPathOverride, "ffmpeg.exe", dirs);
        FfmpegDirectory = FfmpegPath is null ? null : Path.GetDirectoryName(FfmpegPath);

        ToolsDirectory = YtDlpPath is not null
            ? Path.GetDirectoryName(YtDlpPath)
            : FfmpegPath is not null ? Path.GetDirectoryName(FfmpegPath) : dirs.FirstOrDefault(Directory.Exists);
    }

    private static IEnumerable<string> CandidateToolDirectories()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "tools");

        // Walk up looking for <repo>/tools (covers bin/x64/Debug/net10.0-.../win-x64).
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir is not null; i++)
        {
            yield return Path.Combine(dir.FullName, "tools");
            dir = dir.Parent;
        }
    }

    private static string? Resolve(string? explicitPath, string exeName, List<string> directories)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath) && File.Exists(explicitPath))
            return explicitPath;

        foreach (var d in directories)
        {
            var candidate = Path.Combine(d, exeName);
            if (File.Exists(candidate)) return candidate;
        }

        return FindOnPath(exeName);
    }

    private static string? FindOnPath(string exeName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path)) return null;

        foreach (var entry in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(entry.Trim(), exeName);
                if (File.Exists(candidate)) return candidate;
            }
            catch
            {
                // Ignore malformed PATH entries.
            }
        }

        return null;
    }
}
