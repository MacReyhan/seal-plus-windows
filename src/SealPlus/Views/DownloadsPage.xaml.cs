using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using SealPlus.Models;
using SealPlus.Services;
using SealPlus.ViewModels;

namespace SealPlus.Views;

public sealed partial class DownloadsPage : Page
{
    public DownloadsViewModel ViewModel { get; } = new();

    public DownloadsPage()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Attach();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.Detach();
        base.OnNavigatedFrom(e);
    }

    private static DownloadTask? TaskFrom(object sender)
        => (sender as FrameworkElement)?.DataContext as DownloadTask;

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        if (TaskFrom(sender) is { } task) AppServices.Downloads.Cancel(task);
    }

    private void OnRetryClick(object sender, RoutedEventArgs e)
    {
        if (TaskFrom(sender) is { } task) AppServices.Downloads.Retry(task);
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (TaskFrom(sender) is { } task && task.HasOutputFile) DialogService.OpenPath(task.OutputFilePath);
    }

    private void OnRevealClick(object sender, RoutedEventArgs e)
    {
        if (TaskFrom(sender) is not { } task) return;
        if (task.HasOutputFile) DialogService.RevealInExplorer(task.OutputFilePath);
        else DialogService.OpenPath(task.OutputDirectory);
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (TaskFrom(sender) is { } task) AppServices.Downloads.Remove(task);
    }
}
