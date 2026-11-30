using System.Collections.ObjectModel;
using SealPlus.Models;
using SealPlus.Services;

namespace SealPlus.ViewModels;

public sealed class HistoryViewModel : ObservableObject
{
    public HistoryViewModel()
    {
        OpenCommand = new RelayCommand<HistoryEntry>(e => { if (e is not null) DialogService.OpenPath(e.FilePath); });
        RevealCommand = new RelayCommand<HistoryEntry>(e => { if (e is not null) DialogService.RevealInExplorer(e.FilePath); });
        RemoveCommand = new RelayCommand<HistoryEntry>(e => { if (e is not null) AppServices.History.Remove(e); });
        ClearAllCommand = new RelayCommand(() => AppServices.History.Clear());
    }

    public ObservableCollection<HistoryEntry> Entries => AppServices.History.Entries;

    public RelayCommand<HistoryEntry> OpenCommand { get; }
    public RelayCommand<HistoryEntry> RevealCommand { get; }
    public RelayCommand<HistoryEntry> RemoveCommand { get; }
    public RelayCommand ClearAllCommand { get; }

    public bool IsEmpty => Entries.Count == 0;

    public string Summary => Entries.Count == 0
        ? "Completed downloads will appear here."
        : $"{Entries.Count} completed download{(Entries.Count == 1 ? "" : "s")}";

    public void NotifyChanged()
    {
        Raise(nameof(IsEmpty));
        Raise(nameof(Summary));
    }
}
