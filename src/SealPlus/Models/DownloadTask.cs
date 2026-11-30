using SealPlus.ViewModels;

namespace SealPlus.Models;

public enum DownloadStatus { Queued, Downloading, Processing, Completed, Failed, Cancelled }

public enum DownloadKind { Video, Audio }

public sealed class DownloadTask : ObservableObject
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Url { get; init; } = "";
    public string Title { get; init; } = "";
    public string Author { get; init; } = "";
    public string? ThumbnailUrl { get; init; }
    public DownloadKind Kind { get; init; }
    public string FormatLabel { get; init; } = "";
    public string FormatExpression { get; init; } = "bv*+ba/b";
    public string AudioFormat { get; init; } = "mp3";
    public string AudioQuality { get; init; } = "0";
    public string OutputDirectory { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;

    private DownloadStatus _status = DownloadStatus.Queued;
    public DownloadStatus Status
    {
        get => _status;
        set
        {
            if (!Set(ref _status, value)) return;
            Raise(nameof(StatusText));
            Raise(nameof(StatusBrushKey));
            Raise(nameof(IsActive));
            Raise(nameof(IsFinished));
            Raise(nameof(CanCancel));
            Raise(nameof(CanRetry));
            Raise(nameof(IsIndeterminate));
            Raise(nameof(ProgressPercent));
        }
    }

    private double _progress;
    public double Progress
    {
        get => _progress;
        set
        {
            if (!Set(ref _progress, Math.Clamp(value, 0, 100))) return;
            Raise(nameof(ProgressPercent));
            Raise(nameof(ProgressText));
        }
    }

    private double? _speed;
    public double? Speed
    {
        get => _speed;
        set
        {
            if (!Set(ref _speed, value)) return;
            Raise(nameof(SpeedText));
            Raise(nameof(DetailText));
        }
    }

    private double? _eta;
    public double? Eta
    {
        get => _eta;
        set
        {
            if (!Set(ref _eta, value)) return;
            Raise(nameof(EtaText));
            Raise(nameof(DetailText));
        }
    }

    private string _errorMessage = "";
    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (!Set(ref _errorMessage, value)) return;
            Raise(nameof(HasError));
            Raise(nameof(DetailText));
        }
    }

    private string _outputFilePath = "";
    public string OutputFilePath
    {
        get => _outputFilePath;
        set
        {
            if (!Set(ref _outputFilePath, value)) return;
            Raise(nameof(HasOutputFile));
            Raise(nameof(DetailText));
        }
    }

    private double? _totalBytes;
    public double? TotalBytes
    {
        get => _totalBytes;
        set
        {
            if (!Set(ref _totalBytes, value)) return;
            Raise(nameof(DetailText));
        }
    }

    public bool IsActive => Status is DownloadStatus.Downloading or DownloadStatus.Processing;
    public bool IsFinished => Status is DownloadStatus.Completed or DownloadStatus.Failed or DownloadStatus.Cancelled;
    public bool CanCancel => Status is DownloadStatus.Queued or DownloadStatus.Downloading or DownloadStatus.Processing;
    public bool CanRetry => Status is DownloadStatus.Failed or DownloadStatus.Cancelled;
    public bool IsIndeterminate => Status == DownloadStatus.Processing;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasOutputFile => !string.IsNullOrWhiteSpace(OutputFilePath) && File.Exists(OutputFilePath);
    public double ProgressPercent => Progress;

    public string StatusText => Status switch
    {
        DownloadStatus.Queued => "Queued",
        DownloadStatus.Downloading => "Downloading",
        DownloadStatus.Processing => "Processing",
        DownloadStatus.Completed => "Completed",
        DownloadStatus.Failed => "Failed",
        DownloadStatus.Cancelled => "Cancelled",
        _ => ""
    };

    public string StatusBrushKey => Status switch
    {
        DownloadStatus.Completed => "SuccessBrush",
        DownloadStatus.Failed => "DangerBrush",
        DownloadStatus.Cancelled => "TextTertiaryBrush",
        DownloadStatus.Queued => "WarnBrush",
        _ => "AccentBrush"
    };

    public string KindGlyph => Kind == DownloadKind.Audio ? "\uE8D6" : "\uE714";

    public string ProgressText => Status switch
    {
        DownloadStatus.Processing => "Finishing up…",
        DownloadStatus.Completed => "Done",
        DownloadStatus.Cancelled => "Cancelled",
        _ => $"{Progress:0}%"
    };

    public string SpeedText => Util.Format.Speed(Speed);
    public string EtaText => Util.Format.Eta(Eta);

    public string DetailText
    {
        get
        {
            if (Status == DownloadStatus.Failed) return ErrorMessage;
            if (Status == DownloadStatus.Completed) return string.IsNullOrEmpty(OutputFilePath) ? "Saved" : OutputFilePath;
            if (Status == DownloadStatus.Queued) return "Waiting for a free slot…";
            var parts = new List<string> { ProgressText };
            if (!string.IsNullOrEmpty(SpeedText)) parts.Add(SpeedText);
            if (!string.IsNullOrEmpty(EtaText)) parts.Add(EtaText);
            return string.Join(" • ", parts);
        }
    }

    public void ResetForRetry()
    {
        Status = DownloadStatus.Queued;
        Progress = 0;
        Speed = null;
        Eta = null;
        ErrorMessage = "";
        OutputFilePath = "";
        TotalBytes = null;
    }
}
