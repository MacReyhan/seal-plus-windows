using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using SealPlus.Models;
using SealPlus.Services;
using SealPlus.ViewModels;

namespace SealPlus.Views;

public sealed partial class HistoryPage : Page
{
    public HistoryViewModel ViewModel { get; } = new();

    public HistoryPage()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    private void OnEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e) => ViewModel.NotifyChanged();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Entries.CollectionChanged -= OnEntriesChanged;
        ViewModel.Entries.CollectionChanged += OnEntriesChanged;
        ViewModel.NotifyChanged();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.Entries.CollectionChanged -= OnEntriesChanged;
        base.OnNavigatedFrom(e);
    }

    private static HistoryEntry? EntryFrom(object sender)
        => (sender as FrameworkElement)?.DataContext as HistoryEntry;

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (EntryFrom(sender) is { } entry) DialogService.OpenPath(entry.FilePath);
    }

    private void OnRevealClick(object sender, RoutedEventArgs e)
    {
        if (EntryFrom(sender) is { } entry) DialogService.RevealInExplorer(entry.FilePath);
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (EntryFrom(sender) is { } entry) AppServices.History.Remove(entry);
    }

    private void OnClearAllClick(object sender, RoutedEventArgs e) => AppServices.History.Clear();
}
