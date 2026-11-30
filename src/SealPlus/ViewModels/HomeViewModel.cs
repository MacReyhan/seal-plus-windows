using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Media;
using SealPlus.Models;
using SealPlus.Services;
using Windows.ApplicationModel.DataTransfer;

namespace SealPlus.ViewModels;

public sealed class HomeViewModel : ObservableObject
{
    private IReadOnlyList<QualityOption> _videoOptions = [];
    private IReadOnlyList<QualityOption> _audioOptions = [];

    public HomeViewModel()
    {
        FetchCommand = new AsyncRelayCommand(FetchAsync, () => !string.IsNullOrWhiteSpace(Url) && !IsLoading);
        PasteCommand = new AsyncRelayCommand(PasteAsync);
        DownloadCommand = new RelayCommand(Download, () => CanDownload);
        ClearCommand = new RelayCommand(Clear);
    }

    public AsyncRelayCommand FetchCommand { get; }
    public AsyncRelayCommand PasteCommand { get; }
    public RelayCommand DownloadCommand { get; }
    public RelayCommand ClearCommand { get; }

    public ObservableCollection<QualityOption> Options { get; } = new();

    public string ToolsStatus => AppServices.Tools.StatusSummary;
    public bool IsToolsReady => AppServices.Tools.HasYtDlp;

    private string _url = "";
    public string Url
    {
        get => _url;
        set
        {
            if (!Set(ref _url, value)) return;
            FetchCommand.RaiseCanExecuteChanged();
        }
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (!Set(ref _isLoading, value)) return;
            Raise(nameof(IsNotLoading));
            FetchCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsNotLoading => !IsLoading;

    private MediaInfo? _info;
    public MediaInfo? Info
    {
        get => _info;
        private set
        {
            if (!Set(ref _info, value)) return;
            Raise(nameof(HasInfo));
            Raise(nameof(HasNoInfo));
            Raise(nameof(Title));
            Raise(nameof(Author));
            Raise(nameof(MetaLine));
            DownloadCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasInfo => Info is not null;
    public bool HasNoInfo => Info is null;

    public string Title => Info?.Title ?? "";
    public string Author => Info?.Author ?? "";
    public string SourceLabel => Info?.SourceLabel ?? "";

    public string MetaLine
    {
        get
        {
            if (Info is null) return "";
            var parts = new List<string>();
            if (Info.Duration is > 0) parts.Add(Info.DurationText);
            if (Info.ViewCount is > 0) parts.Add(Info.ViewsText);
            if (Info.UploadDate is not null) parts.Add(Info.UploadedText);
            if (Info.IsLiveStream) parts.Add("LIVE");
            parts.Add(Info.SourceLabel);
            return string.Join("  •  ", parts);
        }
    }

    private ImageSource? _thumbnail;
    public ImageSource? Thumbnail
    {
        get => _thumbnail;
        private set => Set(ref _thumbnail, value);
    }

    private bool _isAudioMode;
    public bool IsAudioMode
    {
        get => _isAudioMode;
        set
        {
            if (!Set(ref _isAudioMode, value)) return;
            Raise(nameof(IsVideoMode));
            Raise(nameof(ModeHint));
            ApplyMode();
        }
    }

    public bool IsVideoMode
    {
        get => !_isAudioMode;
        set
        {
            if (value) IsAudioMode = false;
        }
    }

    public string ModeHint => IsAudioMode
        ? $"Audio will be converted to {AppServices.Settings.Current.AudioFormat.ToUpperInvariant()}"
        : $"Video will be saved as {AppServices.Settings.Current.VideoContainer.ToUpperInvariant()}";

    private QualityOption? _selectedOption;
    public QualityOption? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (!Set(ref _selectedOption, value)) return;
            Raise(nameof(SelectedOptionSummary));
            DownloadCommand.RaiseCanExecuteChanged();
        }
    }

    public string SelectedOptionSummary => SelectedOption is null
        ? ""
        : $"{SelectedOption.Label}  •  {SelectedOption.Detail}";

    public bool CanDownload => Info is not null && SelectedOption is not null;

    private string _errorMessage = "";
    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (!Set(ref _errorMessage, value)) return;
            Raise(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    private string _statusMessage = "";
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (!Set(ref _statusMessage, value)) return;
            Raise(nameof(HasStatus));
        }
    }

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    private async Task PasteAsync()
    {
        try
        {
            var content = Clipboard.GetContent();
            if (content.Contains(StandardDataFormats.Text))
            {
                var text = await content.GetTextAsync();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    Url = text.Trim();
                    await FetchAsync();
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Write("Clipboard paste failed", ex);
        }
    }

    private async Task FetchAsync()
    {
        var url = Url?.Trim() ?? "";
        if (url.Length == 0) return;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            ErrorMessage = "That doesn't look like a valid link. Paste a full http(s) URL.";
            return;
        }

        AppServices.Tools.Refresh();
        if (!AppServices.Tools.HasYtDlp)
        {
            ErrorMessage = "yt-dlp.exe was not found. Add it to the app's 'tools' folder or set the path in Settings.";
            return;
        }

        IsLoading = true;
        ErrorMessage = "";
        StatusMessage = "";
        Info = null;
        Thumbnail = null;
        Options.Clear();

        try
        {
            var info = await AppServices.YtDlp.GetInfoAsync(url);
            Info = info;
            _videoOptions = info.BuildVideoOptions();
            _audioOptions = info.BuildAudioOptions();
            ApplyMode();
            Thumbnail = await ImageLoader.LoadAsync(info.Thumbnail);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplyMode()
    {
        var source = IsAudioMode ? _audioOptions : _videoOptions;
        Options.Clear();
        foreach (var option in source) Options.Add(option);
        SelectedOption = Options.FirstOrDefault();
        Raise(nameof(SelectedOptionSummary));
    }

    private void Download()
    {
        if (Info is null || SelectedOption is null) return;

        var s = AppServices.Settings.Current;
        var kind = IsAudioMode ? DownloadKind.Audio : DownloadKind.Video;
        var container = IsAudioMode ? s.AudioFormat : s.VideoContainer;
        var targetUrl = string.IsNullOrWhiteSpace(Info.SafeUrl) ? Url.Trim() : Info.SafeUrl;
        var expression = BuildFormatExpression(SelectedOption, kind);

        // Double-clicking Download (or re-clicking after a fetch) shouldn't queue the
        // same job twice — two yt-dlp processes would fight over one output file.
        var duplicate = AppServices.Downloads.Tasks.Any(t =>
            t.Url == targetUrl &&
            t.FormatExpression == expression &&
            t.Status is DownloadStatus.Queued or DownloadStatus.Downloading or DownloadStatus.Processing);

        if (duplicate)
        {
            StatusMessage = "That download is already in progress.";
            return;
        }

        var task = new DownloadTask
        {
            Url = targetUrl,
            Title = Info.Title ?? "Untitled",
            Author = Info.Author,
            ThumbnailUrl = Info.Thumbnail,
            Kind = kind,
            FormatLabel = $"{SelectedOption.Label} • {container.ToUpperInvariant()}",
            FormatExpression = expression,
            AudioFormat = s.AudioFormat,
            AudioQuality = s.AudioQuality,
            OutputDirectory = s.DownloadDirectory
        };

        AppServices.Downloads.Enqueue(task);
        StatusMessage = $"Added “{task.Title}” to the download queue.";
    }

    /// <summary>
    /// Builds the yt-dlp -f expression. For MP4 we explicitly prefer m4a audio:
    /// merging opus into mp4 produces files many Windows players refuse to open.
    /// </summary>
    private static string BuildFormatExpression(QualityOption option, DownloadKind kind)
    {
        if (kind == DownloadKind.Audio) return option.Expression;

        var audioSelector = AppServices.Settings.Current.VideoContainer == "mp4"
            ? "ba[ext=m4a]/ba"
            : "ba";

        if (option.IsBest)
            return $"bv*+{audioSelector}/b";

        if (option.VideoFormatId is { } id)
            return option.IsVideoOnly ? $"{id}+{audioSelector}/{id}" : id;

        return option.Expression;
    }

    private void Clear()
    {
        Url = "";
        Info = null;
        Thumbnail = null;
        Options.Clear();
        _videoOptions = [];
        _audioOptions = [];
        ErrorMessage = "";
        StatusMessage = "";
    }

    public void RefreshToolStatus()
    {
        AppServices.Tools.Refresh();
        Raise(nameof(ToolsStatus));
        Raise(nameof(IsToolsReady));
        Raise(nameof(ModeHint));
    }
}
