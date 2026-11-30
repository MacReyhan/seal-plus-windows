using System.Text.Json;
using System.Text.Json.Serialization;
using SealPlus.Models;

namespace SealPlus.Services;

public sealed class YtDlpException : Exception
{
    public YtDlpException(string message) : base(message) { }
}

public sealed class YtDlpService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly ToolService _tools;
    private readonly SettingsService _settings;

    public YtDlpService(ToolService tools, SettingsService settings)
    {
        _tools = tools;
        _settings = settings;
    }

    public async Task<MediaInfo> GetInfoAsync(string url, CancellationToken ct = default)
    {
        var exe = _tools.YtDlpPath
                  ?? throw new YtDlpException("yt-dlp.exe was not found. Put it in the app's 'tools' folder or set its path in Settings.");

        var args = new List<string>
        {
            "--ignore-config",
            "--no-warnings",
            "--no-color",
            "--encoding", "utf-8",
            "--socket-timeout", "30",
            "--retries", "3",
            "--no-playlist"
        };

        AddAuthArguments(args);
        args.Add("--dump-single-json");
        args.Add(url.Trim());

        var result = await ProcessRunner.RunAsync(exe, args, cancellationToken: ct).ConfigureAwait(false);

        if (result.Cancelled) throw new OperationCanceledException(ct);
        if (result.ExitCode != 0) throw new YtDlpException(ExtractError(result.StandardError));

        MediaInfo? info;
        try
        {
            info = JsonSerializer.Deserialize<MediaInfo>(result.StandardOutput, JsonOptions);
        }
        catch (JsonException ex)
        {
            AppLog.Write("Could not parse yt-dlp JSON output", ex);
            throw new YtDlpException("Could not read the video information returned by yt-dlp.");
        }

        if (info is null || string.IsNullOrWhiteSpace(info.Title))
            throw new YtDlpException("yt-dlp returned no usable information for this link.");

        info.Formats ??= [];
        return info;
    }

    public async Task<string?> GetVersionAsync(CancellationToken ct = default)
    {
        if (_tools.YtDlpPath is not { } exe) return null;
        try
        {
            var result = await ProcessRunner.RunAsync(exe, ["--version"], cancellationToken: ct).ConfigureAwait(false);
            return result.ExitCode == 0 ? result.StandardOutput.Trim() : null;
        }
        catch (Exception ex)
        {
            AppLog.Write("Could not read yt-dlp version", ex);
            return null;
        }
    }

    public void AddAuthArguments(List<string> args)
    {
        var s = _settings.Current;
        switch (s.CookieMode)
        {
            case CookieMode.Browser when !string.IsNullOrWhiteSpace(s.CookieBrowser):
                args.Add("--cookies-from-browser");
                args.Add(s.CookieBrowser);
                break;
            case CookieMode.File when !string.IsNullOrWhiteSpace(s.CookieFile) && File.Exists(s.CookieFile):
                args.Add("--cookies");
                args.Add(s.CookieFile);
                break;
        }
    }

    public static string ExtractError(string stderr)
    {
        if (string.IsNullOrWhiteSpace(stderr)) return "yt-dlp failed without reporting a reason.";

        var lines = stderr.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => !l.StartsWith("WARNING", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var errorLine = lines.LastOrDefault(l => l.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase));
        if (errorLine is not null)
            return errorLine["ERROR:".Length..].Trim();

        return lines.LastOrDefault() ?? "yt-dlp failed without reporting a reason.";
    }
}
