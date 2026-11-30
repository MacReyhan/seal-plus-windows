using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SealPlus.Services;
using SealPlus.Views;
using Windows.Graphics;

namespace SealPlus;

public sealed partial class MainWindow : Window
{
    private readonly Dictionary<string, Type> _pages = new()
    {
        ["home"] = typeof(HomePage),
        ["downloads"] = typeof(DownloadsPage),
        ["history"] = typeof(HistoryPage),
        ["settings"] = typeof(SettingsPage)
    };

    private bool _navigating;

    public static MainWindow? Instance { get; private set; }

    public MainWindow()
    {
        Instance = this;
        InitializeComponent();

        Title = "Seal Plus";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDrag);

        ConfigureWindow();

        Closed += (_, _) =>
        {
            try { AppServices.Downloads.CancelAll(); }
            catch (Exception ex) { AppLog.Write("Failed to cancel downloads on close", ex); }
        };

        Nav.SelectedItem = Nav.MenuItems[0];
        Navigate("home");
    }

    private void ConfigureWindow()
    {
        try
        {
            AppWindow.Resize(new SizeInt32(1200, 820));

            var titleBar = AppWindow.TitleBar;
            titleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
            titleBar.ButtonForegroundColor = Microsoft.UI.Colors.White;
            titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 150, 150, 170);
            titleBar.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(36, 255, 255, 255);
            titleBar.ButtonHoverForegroundColor = Microsoft.UI.Colors.White;
            titleBar.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(60, 255, 255, 255);

            var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(icon)) AppWindow.SetIcon(icon);
        }
        catch (Exception ex)
        {
            AppLog.Write("Window chrome setup failed", ex);
        }
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (_navigating) return;
        if (args.SelectedItemContainer?.Tag is string tag) Navigate(tag);
    }

    private void Navigate(string tag)
    {
        if (!_pages.TryGetValue(tag, out var pageType)) return;
        if (ContentFrame.CurrentSourcePageType == pageType) return;

        ContentFrame.Navigate(pageType);
    }

    public void NavigateTo(string tag)
    {
        if (!_pages.ContainsKey(tag)) return;

        _navigating = true;
        try
        {
            foreach (var item in Nav.MenuItems.Concat(Nav.FooterMenuItems))
            {
                if (item is NavigationViewItem navItem && (navItem.Tag as string) == tag)
                {
                    Nav.SelectedItem = navItem;
                    break;
                }
            }

            Navigate(tag);
        }
        finally
        {
            _navigating = false;
        }
    }
}
