using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using SealPlus.Models;
using SealPlus.Services;

namespace SealPlus.ViewModels;

public sealed class DownloadsViewModel : ObservableObject
{
    public DownloadsViewModel()
    {
        CancelCommand = new RelayCommand<DownloadTask>(t => { if (t is not null) AppServices.Downloads.Cancel(t); });
        RetryCommand = new RelayCommand<DownloadTask>(t => { if (t is not null) AppServices.Downloads.Retry(t); });
        RemoveCommand = new RelayCommand<DownloadTask>(t => { if (t is not null) AppServices.Downloads.Remove(t); });
        OpenFileCommand = new RelayCommand<DownloadTask>(t =>
        {
            if (t is null) return;
            if (t.HasOutputFile) DialogService.OpenPath(t.OutputFilePath);
            else DialogService.RevealInExplorer(t.OutputDirectory);
        });
        RevealCommand = new RelayCommand<DownloadTask>(t =>
        {
            if (t is null) return;
            if (t.HasOutputFile) DialogService.RevealInExplorer(t.OutputFilePath);
            else DialogService.OpenPath(t.OutputDirectory);
        });
        ClearFinishedCommand = new RelayCommand(() => AppServices.Downloads.ClearFinished());
    }

    public ObservableCollection<DownloadTask> Tasks => AppServices.Downloads.Tasks;

    /// <summary>Subscribes while the page is on screen; call from OnNavigatedTo.</summary>
    public void Attach()
    {
        Tasks.CollectionChanged -= OnCollectionChanged;
        Tasks.CollectionChanged += OnCollectionChanged;

        foreach (var task in Tasks) task.PropertyChanged -= OnTaskPropertyChanged;
        foreach (var task in Tasks) task.PropertyChanged += OnTaskPropertyChanged;

        NotifyChanged();
    }

    /// <summary>Releases the shared collection so old pages can be collected.</summary>
    public void Detach()
    {
        Tasks.CollectionChanged -= OnCollectionChanged;
        foreach (var task in Tasks) task.PropertyChanged -= OnTaskPropertyChanged;
    }

    public RelayCommand<DownloadTask> CancelCommand { get; }
    public RelayCommand<DownloadTask> RetryCommand { get; }
    public RelayCommand<DownloadTask> RemoveCommand { get; }
    public RelayCommand<DownloadTask> OpenFileCommand { get; }
    public RelayCommand<DownloadTask> RevealCommand { get; }
    public RelayCommand ClearFinishedCommand { get; }

    public bool IsEmpty => Tasks.Count == 0;

    public string Summary
    {
        get
        {
            if (Tasks.Count == 0) return "Nothing in the queue yet.";

            var active = Tasks.Count(t => t.IsActive);
            var queued = Tasks.Count(t => t.Status == DownloadStatus.Queued);
            if (active == 0 && queued == 0) return $"{Tasks.Count} finished";
            return $"{active} downloading • {queued} queued";
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
            foreach (DownloadTask task in e.NewItems) task.PropertyChanged += OnTaskPropertyChanged;

        if (e.OldItems is not null)
            foreach (DownloadTask task in e.OldItems) task.PropertyChanged -= OnTaskPropertyChanged;

        NotifyChanged();
    }

    private void OnTaskPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DownloadTask.Status)) NotifyChanged();
    }

    public void NotifyChanged()
    {
        Raise(nameof(IsEmpty));
        Raise(nameof(Summary));
    }
}
