using System.Diagnostics;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.Storage.Pickers;
using WinRT.Interop;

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
        Content = BuildContent();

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

    private UIElement BuildContent()
    {
        var root = new StackPanel
        {
            Padding = new Thickness(48, 64, 48, 64),
            Spacing = 32
        };

        // Header Title Area
        var headerPanel = new StackPanel { Spacing = 8 };
        headerPanel.Children.Add(new TextBlock
        {
            Text = "AirPlay Receiver Configurator",
            FontSize = 40,
            FontWeight = FontWeights.Bold,
            CharacterSpacing = -20
        });
        
        var sub = BoundTextBlock("Subtitle");
        sub.Opacity = 0.6;
        sub.FontSize = 16;
        headerPanel.Children.Add(sub);
        root.Children.Add(headerPanel);

        // Grid Layout for Status and Session controls
        var topGrid = new Grid
        {
            ColumnSpacing = 24,
            RowSpacing = 24
        };
        topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // Network Status Card (Left Column)
        var networkPanel = new StackPanel { Spacing = 12 };
        networkPanel.Children.Add(new TextBlock { Text = "Network Status", Opacity = 0.5, FontSize = 12, FontWeight = FontWeights.SemiBold });
        
        var adName = BoundTextBlock("AdvertisedDeviceName", isBold: true);
        adName.FontSize = 18;
        networkPanel.Children.Add(adName);
        
        networkPanel.Children.Add(BoundTextBlock("PrimaryEndpoint"));
        networkPanel.Children.Add(BoundTextBlock("StatusTitle"));
        networkPanel.Children.Add(BoundTextBlock("StatusMessage"));
        networkPanel.Children.Add(BoundTextBlock("ConnectionStepsText"));
        
        var statusCard = CreateCard(null, networkPanel);
        Grid.SetColumn(statusCard, 0);
        topGrid.Children.Add(statusCard);

        // Primary Session Actions Card (Right Column)
        var sessionPanel = new StackPanel { Spacing = 16 };
        sessionPanel.Children.Add(new TextBlock { Text = "Session Control", Opacity = 0.5, FontSize = 12, FontWeight = FontWeights.SemiBold });
        
        var sessionButtons = new StackPanel { Spacing = 12, Orientation = Orientation.Horizontal };
        sessionButtons.Children.Add(CommandButton("Start Receiver", "StartReceiverCommand", isPrimary: true));
        sessionButtons.Children.Add(CommandButton("Stop Receiver", "StopReceiverCommand"));
        sessionButtons.Children.Add(CommandButton("Clear Logs", "ClearLogsCommand"));
        
        sessionPanel.Children.Add(sessionButtons);

        var setupPanel = new StackPanel { Spacing = 12, Margin = new Thickness(0, 24, 0, 0) };
        setupPanel.Children.Add(new TextBlock { Text = "Backend Setup", Opacity = 0.5, FontSize = 12, FontWeight = FontWeights.SemiBold });
        var scriptPathBox = BoundReadOnlyTextBox("SetupScriptPath");
        scriptPathBox.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(10, 255, 255, 255));
        setupPanel.Children.Add(scriptPathBox);
        setupPanel.Children.Add(HorizontalButtons(
            ActionButton("Run setup script", RunSetupScriptButton_Click, isPrimary: true, isEnabledPropertyName: "HasSetupScript"),
            ActionButton("Open script location", OpenSetupScriptButton_Click, isEnabledPropertyName: "HasSetupScript")));
        sessionPanel.Children.Add(setupPanel);

        var actionsCard = CreateCard(null, sessionPanel);
        Grid.SetColumn(actionsCard, 1);
        topGrid.Children.Add(actionsCard);

        root.Children.Add(topGrid);

        // Configuration Expander
        var settingsPanel = new StackPanel { Spacing = 20, Padding = new Thickness(12, 24, 12, 12) };
        
        var settingsGrid = new Grid { ColumnSpacing = 24, RowSpacing = 24 };
        settingsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        settingsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var leftSettings = new StackPanel { Spacing = 16 };
        leftSettings.Children.Add(BoundTextBox("AirPlay Room Name", "DeviceName"));
        leftSettings.Children.Add(BoundCheckBox("Append this PC name", "AppendHostName"));
        leftSettings.Children.Add(BoundCheckBox("Use lower latency (-vsync no)", "UseLowLatencyMirror"));
        leftSettings.Children.Add(BoundCheckBox("Prefer d3d12videosink", "PreferDirect3D12Sink"));
        Grid.SetColumn(leftSettings, 0);
        settingsGrid.Children.Add(leftSettings);

        var rightSettings = new StackPanel { Spacing = 16 };
        rightSettings.Children.Add(BoundTextBox("Fixed password", "Password"));
        rightSettings.Children.Add(BoundCheckBox("Require one-time PIN pairing", "UsePinAuthentication"));
        rightSettings.Children.Add(BoundTextBox("uxplay.exe path", "BackendPath"));
        rightSettings.Children.Add(BoundMultilineTextBox("Advanced arguments (one token per line)", "AdvancedArguments", 80));
        Grid.SetColumn(rightSettings, 1);
        settingsGrid.Children.Add(rightSettings);

        settingsPanel.Children.Add(settingsGrid);

        var savePanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        savePanel.Children.Add(ActionButton("Browse backend", BrowseBackendButton_Click));
        savePanel.Children.Add(CommandButton("Refresh IP", "RefreshNetworkCommand"));
        savePanel.Children.Add(CommandButton("Save Settings", "SaveSettingsCommand", isPrimary: true));
        settingsPanel.Children.Add(savePanel);

        var expander = new Expander
        {
            Header = new TextBlock { Text = "AirPlay Configuration Settings", FontWeight = FontWeights.SemiBold, FontSize = 16, Margin = new Thickness(0, 4, 0, 4) },
            Content = settingsPanel,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(15, 255, 255, 255)),
            CornerRadius = new CornerRadius(12)
        };
        root.Children.Add(expander);

        // Terminal Output Card
        var terminalPanel = new StackPanel { Spacing = 12 };
        terminalPanel.Children.Add(new TextBlock { Text = "TERMINAL LOGS", Foreground = (Brush)Application.Current.Resources["SystemControlForegroundAccentBrush"], FontSize = 12, FontWeight = FontWeights.Bold, CharacterSpacing = 50 });
        terminalPanel.Children.Add(BoundLogTextBox());
        root.Children.Add(CreateCard(null, terminalPanel));

        var scrollViewer = new ScrollViewer
        {
            Content = root,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };

        scrollViewer.DataContext = viewModel;
        return scrollViewer;
    }

    private static Border CreateCard(string? title, UIElement content)
    {
        var cardContent = new StackPanel { Spacing = 12, Padding = new Thickness(24) };
        if (!string.IsNullOrEmpty(title))
        {
            cardContent.Children.Add(new TextBlock 
            { 
                Text = title.ToUpperInvariant(), 
                FontSize = 12, 
                FontWeight = FontWeights.Bold,
                CharacterSpacing = 50,
                Foreground = (Brush)Application.Current.Resources["SystemControlForegroundAccentBrush"]
            });
        }
        cardContent.Children.Add(content);

        return new Border
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(15, 255, 255, 255)), // Glassmorphism slight white layer
            BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(30, 255, 255, 255)), 
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Child = cardContent
        };
    }

    private static TextBlock BoundTextBlock(string propertyName, bool isBold = false)
    {
        var textBlock = new TextBlock
        {
            TextWrapping = TextWrapping.WrapWholeWords,
            FontWeight = isBold ? FontWeights.SemiBold : FontWeights.Normal
        };

        textBlock.SetBinding(TextBlock.TextProperty, OneWay(propertyName));
        return textBlock;
    }

    private static TextBox BoundTextBox(string header, string propertyName)
    {
        var textBox = new TextBox
        {
            Header = header,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        textBox.SetBinding(TextBox.TextProperty, TwoWay(propertyName));
        return textBox;
    }

    private static TextBox BoundMultilineTextBox(string header, string propertyName, double minHeight)
    {
        var textBox = new TextBox
        {
            Header = header,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = minHeight,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        textBox.SetBinding(TextBox.TextProperty, TwoWay(propertyName));
        return textBox;
    }

    private static TextBox BoundReadOnlyTextBox(string propertyName)
    {
        var textBox = new TextBox
        {
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        textBox.SetBinding(TextBox.TextProperty, OneWay(propertyName));
        return textBox;
    }

    private static TextBox BoundLogTextBox()
    {
        var textBox = new TextBox
        {
            AcceptsReturn = true,
            FontFamily = new FontFamily("Consolas"),
            IsReadOnly = true,
            MinHeight = 360,
            TextWrapping = TextWrapping.Wrap,
            CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(180, 0, 0, 0)),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 220, 220, 220)),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        textBox.SetBinding(TextBox.TextProperty, OneWay("LogText"));
        return textBox;
    }

    private static CheckBox BoundCheckBox(string content, string propertyName)
    {
        var checkBox = new CheckBox { Content = content };
        checkBox.SetBinding(CheckBox.IsCheckedProperty, TwoWay(propertyName));
        return checkBox;
    }

    private static Button CommandButton(string content, string propertyName, bool isPrimary = false)
    {
        var button = new Button { Content = content, CornerRadius = new CornerRadius(8) };
        if (isPrimary)
        {
            button.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        }
        button.SetBinding(Button.CommandProperty, OneWay(propertyName));
        return button;
    }

    private static Button ActionButton(
        string content,
        RoutedEventHandler handler,
        bool isPrimary = false,
        string? isEnabledPropertyName = null)
    {
        var button = new Button { Content = content, CornerRadius = new CornerRadius(8) };
        if (isPrimary)
        {
            button.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        }

        if (!string.IsNullOrWhiteSpace(isEnabledPropertyName))
        {
            button.SetBinding(Button.IsEnabledProperty, OneWay(isEnabledPropertyName));
        }

        button.Click += handler;
        return button;
    }

    private static StackPanel HorizontalButtons(params Button[] buttons)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        foreach (var button in buttons) panel.Children.Add(button);
        return panel;
    }

    private static Binding OneWay(string propertyName)
    {
        return new Binding { Path = new PropertyPath(propertyName), Mode = BindingMode.OneWay };
    }

    private static Binding TwoWay(string propertyName)
    {
        return new Binding
        {
            Path = new PropertyPath(propertyName),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        };
    }

    private async void BrowseBackendButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".exe");
        picker.SuggestedStartLocation = PickerLocationId.ComputerFolder;

        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        viewModel.BackendPath = file.Path;
        await viewModel.PersistSettingsAsync();
    }

    private async void OpenSetupScriptButton_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(viewModel.SetupScriptPath))
        {
            await ShowMessageAsync("Setup script missing", "The setup script was not found in the workspace.");
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{viewModel.SetupScriptPath}\"",
            UseShellExecute = true
        });
    }

    private async void RunSetupScriptButton_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(viewModel.SetupScriptPath))
        {
            await ShowMessageAsync("Setup script missing", "The setup script was not found in the workspace.");
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoLogo -NoProfile -ExecutionPolicy Bypass -File \"{viewModel.SetupScriptPath}\"",
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(viewModel.SetupScriptPath) ?? Environment.CurrentDirectory
        });
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        if (Content is not FrameworkElement contentRoot)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = "Close",
            XamlRoot = contentRoot.XamlRoot
        };

        await dialog.ShowAsync();
    }
}
