using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using SealPlus.Models;
using SealPlus.ViewModels;
using Windows.System;

namespace SealPlus.Views;

public sealed partial class HomePage : Page
{
    public HomeViewModel ViewModel { get; } = new();

    public HomePage()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.RefreshToolStatus();
    }

    private void OnUrlKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        if (ViewModel.FetchCommand.CanExecute(null))
            ViewModel.FetchCommand.Execute(null);
    }

    private void OnQualityContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        // The default automation name is the record's ToString(); give screen
        // readers something readable and keep UIA lookups simple.
        if (args.Item is QualityOption option)
            AutomationProperties.SetName(args.ItemContainer, $"{option.Label}, {option.Detail}");
    }

    private void OnVideoPillClick(object sender, RoutedEventArgs e)
    {
        ViewModel.IsAudioMode = false;
        VideoPill.IsChecked = true;
        AudioPill.IsChecked = false;
    }

    private void OnAudioPillClick(object sender, RoutedEventArgs e)
    {
        ViewModel.IsAudioMode = true;
        VideoPill.IsChecked = false;
        AudioPill.IsChecked = true;
    }
}
