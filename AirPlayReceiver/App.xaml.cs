using AirPlayReceiver.ViewModels;
using Microsoft.UI.Xaml;

namespace AirPlayReceiver;

public partial class App : Application
{
    private MainWindow? mainWindow;

    public App()
    {
        InitializeComponent();

        SettingsService = new AppSettingsService();
        NetworkInfoService = new NetworkInfoService();
        UxPlayService = new UxPlayService();

        AppDomain.CurrentDomain.ProcessExit += (_, _) => UxPlayService.Dispose();
    }

    public AppSettingsService SettingsService { get; }

    public NetworkInfoService NetworkInfoService { get; }

    public UxPlayService UxPlayService { get; }

    public MainWindow? MainWindowInstance => mainWindow;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        mainWindow ??= new MainWindow(
            new MainViewModel(
                SettingsService,
                NetworkInfoService,
                UxPlayService));

        mainWindow.Activate();
    }
}
