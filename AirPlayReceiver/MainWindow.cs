using AirPlayReceiver.Views;
using AirPlayReceiver.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace AirPlayReceiver;

public sealed class MainWindow : Window
{
    private readonly MainViewModel viewModel;
    private bool initialized;

    public MainWindow(MainViewModel viewModel)
    {
        this.viewModel = viewModel;

        Title = "AirPlay Receiver";
        SystemBackdrop = new MicaBackdrop();
        Content = new MainPage(viewModel);

        Activated += OnActivated;
        Closed += OnClosed;
    }

    private async void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (initialized)
        {
            return;
        }

        initialized = true;
        await viewModel.InitializeAsync();
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        viewModel.Dispose();
    }
}
