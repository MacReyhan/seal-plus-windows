using Microsoft.UI.Xaml;
using SealPlus.Services;

namespace SealPlus;

public partial class App : Application
{
    private Window? _window;

    public static Window? MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            AppLog.Write("Unhandled exception", e.Exception);
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        AppServices.Initialize();

        _window = new MainWindow();
        MainWindow = _window;
        _window.Activate();
    }
}
