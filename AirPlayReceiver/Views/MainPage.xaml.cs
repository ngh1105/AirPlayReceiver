namespace AirPlayReceiver.Views;

public partial class MainPage : Page
{
    private int count;

    public MainPage()
    {
        InitializeComponent();
    }

    private void OnCountClicked(object sender, RoutedEventArgs e)
    {
        txtCount.Text = $"Current count: {count++}";
    }
}
