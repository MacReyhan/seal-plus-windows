using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using SealPlus.ViewModels;

namespace SealPlus.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; } = new();

    public SettingsPage()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.RefreshToolsCommand.Execute(null);
    }
}
