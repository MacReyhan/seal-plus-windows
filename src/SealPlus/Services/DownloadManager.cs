using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using Microsoft.UI.Dispatching;
using SealPlus.Models;

namespace SealPlus.Services;

/// <summary>
/// Owns the download queue: schedules tasks up to the configured concurrency limit,
/// streams progress from yt-dlp, and records completed downloads in history.
/// </summary>
public sealed class DownloadManager
{
    private readonly SettingsService _settings;
    private readonly ToolService _tools;
    private readonly YtDlpService _ytdlp;
    private readonly HistoryService _history;
    private readonly DispatcherQueue _dispatcher;

    private readonly object _sync = new();
    private readonly List<DownloadTask> _pending = [];
    private readonly Dictionary<string, CancellationTokenSource> _cancellations = new();
    private int _running;

    public DownloadManager(SettingsService settings, ToolService tools, YtDlpService ytdlp, HistoryService history)
    {
        _settings = settings;
        _tools = tools;
        _ytdlp = ytdlp;
        _history = history;
        _dispatcher = DispatcherQueue.GetForCurrentThread()
                      ?? throw new InvalidOperationException("DownloadManager must be created on the UI thread.");
    }

    public ObservableCollection<DownloadTask> Tasks { get; } = new();

    public int ActiveCount
    {
        get
        {
            lock (_sync) return _running;
        }
    }

    public DownloadTask Enqueue(DownloadTask task)
    {
        Directory.CreateDirectory(task.OutputDirectory);
        AppLog.Write($"Enqueue {task.Id} fmt={task.FormatExpression} url={task.Url}");
        _dispatcher.TryEnqueue(() => Tasks.Insert(0, task));
        lock (_sync) _pending.Add(task);
        Schedule();
        return task;
    }

    public void Cancel(DownloadTask task)
    {
        bool removed;
        lock (_sync) removed = _pending.Remove(task);

        if (removed)
        {
            Update(task, t => t.Status = DownloadStatus.Cancelled);
            return;
        }

        lock (_sync)
        {
            if (_cancellations.TryGetValue(task.Id, out var cts))
            {
                try { cts.Cancel(); } catch { }
            }
        }
    }

    public void Retry(DownloadTask task)
    {
        Update(task, t => t.ResetForRetry());
        lock (_sync) _pending.Add(task);
        Schedule();
    }

    public void Remove(DownloadTask task)
    {
        if (task.CanCancel) Cancel(task);
        _dispatcher.TryEnqueue(() => Tasks.Remove(task));
    }

    public void ClearFinished()
    {
        _dispatcher.TryEnqueue(() =>
        {
            foreach (var task in Tasks.Where(t => t.IsFinished).ToList())
                Tasks.Remove(task);
        });
    }

    /// <summary>Stops every running download. Called when the app is closing so no
    /// yt-dlp process is left writing files in the background.</summary>
    public void CancelAll()
    {
        List<CancellationTokenSource> sources;
        lock (_sync) sources = _cancellations.Values.ToList();

        foreach (var cts in sources)
        {
            try { cts.Cancel(); } catch { }
        }
    }

    private void Schedule()
    {
        List<DownloadTask> toStart = [];
        lock (_sync)
        {
            var limit = Math.Max(1, _settings.Current.MaxConcurrent);
            while (_running < limit && _pending.Count > 0)
            {
                var next = _pending[0];
                _pending.RemoveAt(0);
                if (next.Status is DownloadStatus.Cancelled) continue;
                _running++;
                toStart.Add(next);
            }
        }

        foreach (var task in toStart)
            _ = RunAsync(task);
    }

    private async Task RunAsync(DownloadTask task)
    {
        var cts = new CancellationTokenSource();
        lock (_sync) _cancellations[task.Id] = cts;

        var startedAt = DateTime.Now;
        var state = new ProgressState();

        try
        {
            Update(task, t => t.Status = DownloadStatus.Downloading);

            var exe = _tools.YtDlpPath
                      ?? throw new YtDlpException("yt-dlp.exe was not found. Put it in the app's 'tools' folder or set its path in Settings.");

            var args = BuildArguments(task);
            AppLog.Write($"Starting download {task.Id}: {exe} {string.Join(' ', args)}");

            var result = await ProcessRunner.RunAsync(
                exe, args,
                line => HandleLine(task, line, state),
                null,
                cts.Token).ConfigureAwait(false);

            if (result.Cancelled || cts.IsCancellationRequested)
            {
                Update(task, t =>
                {
                    t.Status = DownloadStatus.Cancelled;
                    t.Speed = null;
                    t.Eta = null;
                });
                return;
            }

            if (result.ExitCode != 0)
            {
                var message = YtDlpService.ExtractError(result.StandardError);
                AppLog.Write($"Download {task.Id} failed: {message}");
                Update(task, t =>
                {
                    t.Status = DownloadStatus.Failed;
                    t.Speed = null;
                    t.Eta = null;
                    t.ErrorMessage = message;
                });
                return;
            }

            var filePath = state.OutputPath;
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                filePath = FindNewestFile(task.OutputDirectory, startedAt) ?? "";

            Update(task, t =>
            {
                t.Status = DownloadStatus.Completed;
                t.Progress = 100;
                t.Speed = null;
                t.Eta = null;
                t.OutputFilePath = filePath;
            });

            _dispatcher.TryEnqueue(() => _history.Add(new HistoryEntry
            {
                Title = task.Title,
                Author = task.Author,
                Url = task.Url,
                ThumbnailUrl = task.ThumbnailUrl,
                FilePath = filePath,
                Kind = task.Kind == DownloadKind.Audio ? "Audio" : "Video",
                FormatLabel = task.FormatLabel,
                CompletedAt = DateTimeOffset.Now
            }));

            if (_settings.Current.OpenFolderWhenDone && !string.IsNullOrEmpty(filePath))
            {
                var path = filePath;
                _dispatcher.TryEnqueue(() => DialogService.RevealInExplorer(path));
            }
        }
        catch (Exception ex)
        {
            AppLog.Write($"Download {task.Id} crashed", ex);
            Update(task, t =>
            {
                t.Status = DownloadStatus.Failed;
                t.Speed = null;
                t.Eta = null;
                t.ErrorMessage = ex.Message;
            });
        }
        finally
        {
            lock (_sync)
            {
                _cancellations.Remove(task.Id);
                _running--;
            }

            cts.Dispose();
            Schedule();
        }
    }

    private List<string> BuildArguments(DownloadTask task)
    {
        var s = _settings.Current;

        var args = new List<string>
        {
            "--ignore-config",
            "--no-warnings",
            "--no-color",
            "--encoding", "utf-8",
            "--newline",
            "--no-playlist",
            "--windows-filenames",
            "--socket-timeout", "30",
            "--retries", "5",
            "--fragment-retries", "5"
        };

        if (_tools.FfmpegDirectory is { } ffmpegDir)
        {
            args.Add("--ffmpeg-location");
            args.Add(ffmpegDir);
        }

        _ytdlp.AddAuthArguments(args);

        args.Add("--format");
        args.Add(task.FormatExpression);

        if (task.Kind == DownloadKind.Audio)
        {
            args.Add("--extract-audio");
            args.Add("--audio-format");
            args.Add(task.AudioFormat);
            args.Add("--audio-quality");
            args.Add(task.AudioQuality);
        }
        else
        {
            args.Add("--merge-output-format");
            args.Add(s.VideoContainer);
        }

        if (s.EmbedMetadata) args.Add("--embed-metadata");
        if (s.EmbedThumbnail) args.Add("--embed-thumbnail");
        if (s.EmbedSubtitles && task.Kind == DownloadKind.Video)
        {
            args.Add("--embed-subs");
            args.Add("--sub-langs");
            args.Add("en.*,en");
        }

        args.Add("--output");
        args.Add(Path.Combine(task.OutputDirectory, "%(title).170B [%(id)s].%(ext)s"));

        // Machine-readable progress + final file path.
        args.Add("--progress");
        args.Add("--progress-delta");
        args.Add("0.25");
        args.Add("--progress-template");
        args.Add("download:SEALPROG|%(progress.status)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|" +
                 "%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s|" +
                 "%(progress.fragment_index)s|%(progress.fragment_count)s");
        args.Add("--print");
        args.Add("after_move:SEALFILE|%(filepath)s");

        foreach (var extra in Util.Format.SplitArgs(s.ExtraArgs))
            args.Add(extra);

        args.Add(task.Url);
        return args;
    }

    private void HandleLine(DownloadTask task, string line, ProgressState state)
    {
        if (line.StartsWith("SEALFILE|", StringComparison.Ordinal))
        {
            state.OutputPath = line["SEALFILE|".Length..].Trim();
            return;
        }

        if (!line.StartsWith("SEALPROG|", StringComparison.Ordinal)) return;

        var parts = line.Split('|');
        if (parts.Length < 7) return;

        var status = parts[1];
        var downloaded = ParseNumber(parts[2]);
        var total = ParseNumber(parts[3]) ?? ParseNumber(parts[4]);
        var speed = ParseNumber(parts[5]);
        var eta = ParseNumber(parts[6]);
        var fragmentIndex = parts.Length > 7 ? ParseNumber(parts[7]) : null;
        var fragmentCount = parts.Length > 8 ? ParseNumber(parts[8]) : null;

        double? percent = null;
        if (total is > 0 && downloaded is not null)
            percent = downloaded / total * 100;
        else if (fragmentIndex is > 0 && fragmentCount is > 0)
            percent = fragmentIndex / fragmentCount * 100;

        var finished = status is "finished";

        Update(task, t =>
        {
            if (percent is not null) t.Progress = percent.Value;
            if (total is > 0) t.TotalBytes = total;
            t.Speed = speed;
            t.Eta = eta;
            if (finished && t.Status == DownloadStatus.Downloading)
            {
                t.Status = DownloadStatus.Processing;
                t.Progress = 100;
            }
            else if (status == "downloading" && t.Status == DownloadStatus.Processing)
            {
                // A video+audio pair downloads in two passes: the merge phase only
                // starts once the second stream is done, so go back to Downloading.
                t.Status = DownloadStatus.Downloading;
            }
        });
    }

    private static double? ParseNumber(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw is "NA" or "None") return null;
        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static string? FindNewestFile(string directory, DateTime since)
    {
        try
        {
            if (!Directory.Exists(directory)) return null;
            return new DirectoryInfo(directory)
                .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                .Where(f => !f.Name.EndsWith(".part", StringComparison.OrdinalIgnoreCase)
                            && !f.Name.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase))
                .Where(f => f.LastWriteTime >= since.AddSeconds(-10))
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault()?.FullName;
        }
        catch
        {
            return null;
        }
    }

    private void Update(DownloadTask task, Action<DownloadTask> action)
        => _dispatcher.TryEnqueue(() =>
        {
            try { action(task); }
            catch (Exception ex) { AppLog.Write("Failed to update download task state", ex); }
        });

    private sealed class ProgressState
    {
        public string OutputPath = "";
    }
}
