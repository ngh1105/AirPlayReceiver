using System.Diagnostics;
using AirPlayReceiver.ViewModels;
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace AirPlayReceiver.Views;

public sealed partial class MainPage : Page
{
    private readonly MainViewModel? viewModel;

    public MainPage()
    {
        InitializeComponent();
    }

    public MainPage(MainViewModel viewModel)
        : this()
    {
        this.viewModel = viewModel;
        DataContext = viewModel;
        RootScrollViewer.Content = BuildContent();
    }

    private UIElement BuildContent()
    {
        var wrapper = new Grid
        {
            Padding = new Thickness(40, 32, 40, 40),
            DataContext = viewModel
        };

        var root = new StackPanel
        {
            MaxWidth = 1360,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 24
        };
        root.ChildrenTransitions = new TransitionCollection
        {
            new EntranceThemeTransition { FromVerticalOffset = 48 },
            new RepositionThemeTransition { IsStaggeringEnabled = false }
        };

        root.Children.Add(BuildHeroCard());
        root.Children.Add(BuildStatusBar());
        root.Children.Add(BuildOverviewGrid());
        root.Children.Add(BuildSettingsGrid());
        root.Children.Add(BuildLogsCard());

        wrapper.Children.Add(root);
        return wrapper;
    }

    private UIElement BuildHeroCard()
    {
        var metricsGrid = new Grid { ColumnSpacing = 12 };
        metricsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metricsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metricsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var roomMetric = CreateHeroMetric("ADVERTISED ROOM", "AdvertisedDeviceName");
        var endpointMetric = CreateHeroMetric("PRIMARY ENDPOINT", "PrimaryEndpoint");
        var backendMetric = CreateHeroMetric("BACKEND STATUS", "BackendHealth");

        Grid.SetColumn(roomMetric, 0);
        Grid.SetColumn(endpointMetric, 1);
        Grid.SetColumn(backendMetric, 2);
        metricsGrid.Children.Add(roomMetric);
        metricsGrid.Children.Add(endpointMetric);
        metricsGrid.Children.Add(backendMetric);

        var heroText = new StackPanel { Spacing = 18 };
        heroText.Children.Add(new Border
        {
            Padding = new Thickness(10, 6, 10, 6),
            CornerRadius = new CornerRadius(999),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = "AIRPLAY CONTROL PLANE",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                CharacterSpacing = 80
            }
        });

        heroText.Children.Add(new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock
                {
                    Text = viewModel?.Title ?? "AirPlay Receiver",
                    FontSize = 42,
                    FontWeight = FontWeights.SemiBold,
                    CharacterSpacing = -18,
                    TextWrapping = TextWrapping.WrapWholeWords
                },
                new TextBlock
                {
                    Text = viewModel?.Subtitle ?? string.Empty,
                    FontSize = 16,
                    MaxWidth = 720,
                    Foreground = SecondaryBrush(),
                    TextWrapping = TextWrapping.WrapWholeWords
                }
            }
        });

        heroText.Children.Add(metricsGrid);

        var actionsGrid = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        actionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        actionsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var startButton = CommandButton("Start receiver", "StartReceiverCommand", isPrimary: true);
        var stopButton = CommandButton("Stop receiver", "StopReceiverCommand");
        var saveButton = CommandButton("Save profile", "SaveSettingsCommand");
        var refreshButton = CommandButton("Refresh network", "RefreshNetworkCommand");

        ConfigureActionButton(startButton);
        ConfigureActionButton(stopButton);
        ConfigureActionButton(saveButton);
        ConfigureActionButton(refreshButton);

        Grid.SetRow(startButton, 0);
        Grid.SetColumn(startButton, 0);
        Grid.SetRow(stopButton, 0);
        Grid.SetColumn(stopButton, 1);
        Grid.SetRow(saveButton, 1);
        Grid.SetColumn(saveButton, 0);
        Grid.SetRow(refreshButton, 1);
        Grid.SetColumn(refreshButton, 1);

        actionsGrid.Children.Add(startButton);
        actionsGrid.Children.Add(stopButton);
        actionsGrid.Children.Add(saveButton);
        actionsGrid.Children.Add(refreshButton);

        var operationsPanel = new StackPanel
        {
            Spacing = 18,
            Children =
            {
                new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        SectionCaption("Operations"),
                        new TextBlock
                        {
                            Text = "Run the receiver, save the launch profile, and recover backend setup without leaving the dashboard.",
                            Foreground = SecondaryBrush(),
                            TextWrapping = TextWrapping.WrapWholeWords
                        }
                    }
                },
                actionsGrid,
                new Border
                {
                    Padding = new Thickness(16),
                    CornerRadius = new CornerRadius(18),
                    Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)),
                    Child = new StackPanel
                    {
                        Spacing = 8,
                        Children =
                        {
                            SectionCaption("Current engine"),
                            BoundTextBlock("BackendSummary")
                        }
                    }
                }
            }
        };

        var heroGrid = new Grid { ColumnSpacing = 28 };
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });

        var operationsCard = CreateGlassPanel(operationsPanel, 22, 22);
        Grid.SetColumn(heroText, 0);
        Grid.SetColumn(operationsCard, 1);
        heroGrid.Children.Add(heroText);
        heroGrid.Children.Add(operationsCard);

        return CreateCard(heroGrid, padding: 24, cornerRadius: 24, background: CreateHeroBrush(), borderThickness: 0);
    }

    private UIElement BuildStatusBar()
    {
        var infoBar = new InfoBar
        {
            IsClosable = false,
            IsOpen = true,
            Severity = InfoBarSeverity.Informational
        };
        infoBar.SetBinding(InfoBar.TitleProperty, OneWay("StatusTitle"));
        infoBar.SetBinding(InfoBar.MessageProperty, OneWay("StatusMessage"));
        return infoBar;
    }

    private UIElement BuildOverviewGrid()
    {
        var grid = new Grid { ColumnSpacing = 20, RowSpacing = 20 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var sessionCard = CreateCard(BuildSessionOverview(), padding: 24, cornerRadius: 24);
        var workspaceCard = CreateCard(BuildWorkspaceDetails(), padding: 24, cornerRadius: 24);

        Grid.SetColumn(sessionCard, 0);
        Grid.SetColumn(workspaceCard, 1);
        grid.Children.Add(sessionCard);
        grid.Children.Add(workspaceCard);

        return grid;
    }

    private UIElement BuildSessionOverview()
    {
        var content = new StackPanel { Spacing = 18 };
        content.Children.Add(SectionHeader(
            "Session overview",
            "A live summary of the room name, local routing, and what to do on the iPhone side."));

        var summaryGrid = new Grid { ColumnSpacing = 16, RowSpacing = 14 };
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summaryGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summaryGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        summaryGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var roomPanel = MetricPanel("Room name", "AdvertisedDeviceName");
        var ipPanel = MetricPanel("Main IP", "PrimaryEndpoint");
        var endpointsPanel = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SectionCaption("Detected endpoints"),
                new TextBlock
                {
                    Foreground = SecondaryBrush(),
                    TextWrapping = TextWrapping.WrapWholeWords
                }
            }
        };
        ((TextBlock)endpointsPanel.Children[1]).SetBinding(TextBlock.TextProperty, OneWay("AllEndpoints"));

        Grid.SetColumn(roomPanel, 0);
        Grid.SetRow(roomPanel, 0);
        Grid.SetColumn(ipPanel, 1);
        Grid.SetRow(ipPanel, 0);
        Grid.SetColumn(endpointsPanel, 0);
        Grid.SetRow(endpointsPanel, 1);
        Grid.SetColumnSpan(endpointsPanel, 2);

        summaryGrid.Children.Add(roomPanel);
        summaryGrid.Children.Add(ipPanel);
        summaryGrid.Children.Add(endpointsPanel);

        content.Children.Add(summaryGrid);
        content.Children.Add(CreateInnerCard(new StackPanel
        {
            Spacing = 8,
            Children =
            {
                SectionCaption("How users connect"),
                BoundTextBlock("ConnectionStepsText")
            }
        }));

        return content;
    }

    private UIElement BuildWorkspaceDetails()
    {
        var content = new StackPanel { Spacing = 18 };
        content.Children.Add(SectionHeader(
            "Workspace details",
            "The packaged shell still exposes the local config file, preferred engine path, and setup helper for quick recovery."));

        var fields = new StackPanel { Spacing = 14 };
        fields.Children.Add(ReadOnlyField("Settings file", "SettingsFilePath"));
        fields.Children.Add(ReadOnlyField("Preferred backend", "RecommendedBackendPath"));
        fields.Children.Add(ReadOnlyField("Setup source", "SetupScriptPath"));

        var buttonsGrid = new Grid { ColumnSpacing = 12 };
        buttonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        buttonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var runSetupButton = ActionButton("Run setup script", RunSetupScriptButton_Click, isPrimary: true, isEnabledPropertyName: "HasSetupScript");
        var openSetupButton = ActionButton("Open script location", OpenSetupScriptButton_Click, isEnabledPropertyName: "HasSetupScript");

        ConfigureActionButton(runSetupButton);
        ConfigureActionButton(openSetupButton);

        Grid.SetColumn(runSetupButton, 0);
        Grid.SetColumn(openSetupButton, 1);
        buttonsGrid.Children.Add(runSetupButton);
        buttonsGrid.Children.Add(openSetupButton);

        fields.Children.Add(buttonsGrid);
        content.Children.Add(fields);
        return content;
    }

    private UIElement BuildSettingsGrid()
    {
        var grid = new Grid { ColumnSpacing = 20, RowSpacing = 20 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var leftColumn = new StackPanel { Spacing = 8 };
        leftColumn.Children.Add(SectionTitle("Identity and access"));
        leftColumn.Children.Add(BuildIdentitySettings());

        var rightColumn = new StackPanel { Spacing = 8 };
        rightColumn.Children.Add(SectionTitle("Engine and performance"));
        rightColumn.Children.Add(BuildEngineSettings());

        Grid.SetColumn(leftColumn, 0);
        Grid.SetColumn(rightColumn, 1);
        grid.Children.Add(leftColumn);
        grid.Children.Add(rightColumn);

        return grid;
    }

    private UIElement BuildIdentitySettings()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(CreateSettingsCard(
            "AirPlay room name",
            "This is the room name broadcast to iPhone or iPad clients.",
            Symbol.Edit,
            BoundTextBox("DeviceName", minWidth: 240)));

        stack.Children.Add(CreateSettingsCard(
            "Append host name",
            "Append this PC name to the advertised room to keep multi-device environments easy to identify.",
            Symbol.World,
            BoundToggleSwitch("AppendHostName")));

        stack.Children.Add(CreateSettingsCard(
            "PIN pairing",
            "Let users pair with a one-time PIN instead of a persistent password.",
            Symbol.Setting,
            BoundToggleSwitch("UsePinAuthentication")));

        stack.Children.Add(CreateSettingsCard(
            "Fixed password",
            "Optional fixed password for private rooms. Leave empty when not needed.",
            Symbol.Setting,
            BoundTextBox("Password", minWidth: 240, placeholderText: "Optional")));

        return stack;
    }

    private UIElement BuildEngineSettings()
    {
        var stack = new StackPanel { Spacing = 8 };

        var backendPanel = new StackPanel { Spacing = 10, MinWidth = 300 };
        backendPanel.Children.Add(BoundTextBox("BackendPath", textWrapping: TextWrapping.Wrap));
        var browseButton = ActionButton("Browse backend", BrowseBackendButton_Click);
        browseButton.HorizontalAlignment = HorizontalAlignment.Left;
        ConfigureActionButton(browseButton);
        backendPanel.Children.Add(browseButton);

        stack.Children.Add(CreateSettingsCard(
            "Backend executable",
            "Point the shell to uxplay.exe, or keep the bundled path if you ship the portable runtime.",
            Symbol.Folder,
            backendPanel));

        var saveButton = CommandButton("Save settings", "SaveSettingsCommand", isPrimary: true);
        ConfigureActionButton(saveButton);
        stack.Children.Add(CreateSettingsCard(
            "Persist configuration",
            "Save the current receiver profile after editing backend or security settings.",
            Symbol.Save,
            saveButton));

        var expander = new SettingsExpander
        {
            Header = "Advanced launch profile",
            Description = "Tune latency, renderer preference, and extra launch switches without crowding the main flow.",
            HeaderIcon = new SymbolIcon(Symbol.Setting)
        };
        expander.Content = new TextBlock
        {
            Text = "These options directly affect the uxplay command line used for new sessions.",
            Foreground = SecondaryBrush(),
            TextWrapping = TextWrapping.WrapWholeWords
        };
        expander.Items.Add(CreateSettingsCard(
            "Lower latency mirror",
            "Reduces latency by starting the receiver with lower synchronization tolerance.",
            Symbol.Play,
            BoundToggleSwitch("UseLowLatencyMirror")));
        expander.Items.Add(CreateSettingsCard(
            "Prefer Direct3D 12 sink",
            "Prefer the Direct3D 12 video sink when the bundled GStreamer runtime supports it.",
            Symbol.Video,
            BoundToggleSwitch("PreferDirect3D12Sink")));
        expander.Items.Add(CreateSettingsCard(
            "Additional arguments",
            "One token per line. These arguments are appended after the core receiver switches.",
            Symbol.Setting,
            BoundMultilineTextBox("AdvancedArguments", minWidth: 320, minHeight: 120)));

        stack.Children.Add(expander);
        return stack;
    }

    private UIElement BuildLogsCard()
    {
        var headerGrid = new Grid { ColumnSpacing = 16 };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var headerText = SectionHeader(
            "Receiver logs",
            "A console-style trace of the live uxplay process, useful for troubleshooting network discovery and backend startup.");

        var clearButton = CommandButton("Clear logs", "ClearLogsCommand");
        ConfigureActionButton(clearButton);
        clearButton.VerticalAlignment = VerticalAlignment.Top;

        Grid.SetColumn(headerText, 0);
        Grid.SetColumn(clearButton, 1);
        headerGrid.Children.Add(headerText);
        headerGrid.Children.Add(clearButton);

        var logBox = new TextBox
        {
            AcceptsReturn = true,
            FontFamily = new FontFamily("Consolas"),
            IsReadOnly = true,
            MinHeight = 340,
            TextWrapping = TextWrapping.Wrap
        };
        logBox.SetBinding(TextBox.TextProperty, OneWay("LogText"));

        return CreateCard(new StackPanel
        {
            Spacing = 18,
            Children =
            {
                headerGrid,
                logBox
            }
        }, padding: 24, cornerRadius: 24);
    }

    private static FrameworkElement CreateHeroMetric(string label, string propertyName)
    {
        return new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(18),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)),
            Child = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    SectionCaption(label),
                    BoundValueTextBlock(propertyName)
                }
            }
        };
    }

    private static SettingsCard CreateSettingsCard(string header, string description, Symbol icon, UIElement content)
    {
        return new SettingsCard
        {
            Header = header,
            Description = description,
            HeaderIcon = new SymbolIcon(icon),
            Content = content
        };
    }

    private static Border CreateCard(
        UIElement content,
        double padding,
        double cornerRadius,
        Brush? background = null,
        double borderThickness = 1)
    {
        return new Border
        {
            Background = background ?? CardBrush(),
            BorderBrush = borderThickness > 0 ? StrokeBrush() : null,
            BorderThickness = new Thickness(borderThickness),
            CornerRadius = new CornerRadius(cornerRadius),
            Padding = new Thickness(padding),
            Child = content
        };
    }

    private static Border CreateGlassPanel(UIElement content, double padding, double cornerRadius)
    {
        return new Border
        {
            Padding = new Thickness(padding),
            CornerRadius = new CornerRadius(cornerRadius),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)),
            Child = content
        };
    }

    private static Border CreateInnerCard(UIElement content)
    {
        return new Border
        {
            Padding = new Thickness(18),
            CornerRadius = new CornerRadius(18),
            Background = LayerBrush(),
            Child = content
        };
    }

    private static UIElement ReadOnlyField(string label, string propertyName)
    {
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(SectionCaption(label));

        var textBox = new TextBox
        {
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap
        };
        textBox.SetBinding(TextBox.TextProperty, OneWay(propertyName));
        stack.Children.Add(textBox);
        return stack;
    }

    private static StackPanel MetricPanel(string label, string propertyName)
    {
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(SectionCaption(label));
        stack.Children.Add(new TextBlock
        {
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.WrapWholeWords
        });
        ((TextBlock)stack.Children[1]).SetBinding(TextBlock.TextProperty, OneWay(propertyName));
        return stack;
    }

    private static StackPanel SectionHeader(string title, string description)
    {
        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SectionTitle(title),
                new TextBlock
                {
                    Text = description,
                    Foreground = SecondaryBrush(),
                    TextWrapping = TextWrapping.WrapWholeWords
                }
            }
        };
    }

    private static TextBlock SectionTitle(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 4, 0, 8)
        };
    }

    private static TextBlock SectionCaption(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Opacity = 0.68,
            CharacterSpacing = 60,
            TextWrapping = TextWrapping.WrapWholeWords
        };
    }

    private static TextBlock BoundValueTextBlock(string propertyName)
    {
        var textBlock = new TextBlock
        {
            FontSize = 24,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.WrapWholeWords
        };
        textBlock.SetBinding(TextBlock.TextProperty, OneWay(propertyName));
        return textBlock;
    }

    private static TextBlock BoundTextBlock(string propertyName)
    {
        var textBlock = new TextBlock { TextWrapping = TextWrapping.WrapWholeWords };
        textBlock.SetBinding(TextBlock.TextProperty, OneWay(propertyName));
        return textBlock;
    }

    private static TextBox BoundTextBox(
        string propertyName,
        double minWidth = 0,
        string placeholderText = "",
        TextWrapping textWrapping = TextWrapping.NoWrap)
    {
        var textBox = new TextBox
        {
            MinWidth = minWidth,
            PlaceholderText = placeholderText,
            TextWrapping = textWrapping
        };
        textBox.SetBinding(TextBox.TextProperty, TwoWay(propertyName));
        return textBox;
    }

    private static TextBox BoundMultilineTextBox(string propertyName, double minWidth, double minHeight)
    {
        var textBox = new TextBox
        {
            AcceptsReturn = true,
            MinWidth = minWidth,
            MinHeight = minHeight,
            TextWrapping = TextWrapping.Wrap
        };
        textBox.SetBinding(TextBox.TextProperty, TwoWay(propertyName));
        return textBox;
    }

    private static ToggleSwitch BoundToggleSwitch(string propertyName)
    {
        var toggle = new ToggleSwitch
        {
            OnContent = "On",
            OffContent = "Off"
        };
        toggle.SetBinding(ToggleSwitch.IsOnProperty, TwoWay(propertyName));
        return toggle;
    }

    private static Button CommandButton(string content, string commandProperty, bool isPrimary = false)
    {
        var button = new Button { Content = content, CornerRadius = new CornerRadius(12) };
        if (isPrimary)
        {
            button.Style = (Style)Application.Current.Resources["AccentButtonStyle"];
        }

        button.SetBinding(Button.CommandProperty, OneWay(commandProperty));
        return button;
    }

    private static Button ActionButton(
        string content,
        RoutedEventHandler handler,
        bool isPrimary = false,
        string? isEnabledPropertyName = null)
    {
        var button = new Button { Content = content, CornerRadius = new CornerRadius(12) };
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

    private static void ConfigureActionButton(Button button)
    {
        button.MinHeight = 44;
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
        if (viewModel is null)
        {
            return;
        }

        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".exe");
        picker.SuggestedStartLocation = PickerLocationId.ComputerFolder;

        var window = ((App)Application.Current).MainWindowInstance;
        if (window is null)
        {
            return;
        }

        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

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
        if (viewModel is null || !File.Exists(viewModel.SetupScriptPath))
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
        if (viewModel is null || !File.Exists(viewModel.SetupScriptPath))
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
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = "Close",
            XamlRoot = XamlRoot
        };

        await dialog.ShowAsync();
    }

    private static Brush CardBrush()
    {
        return ResourceBrush("CardBackgroundFillColorDefaultBrush", Windows.UI.Color.FromArgb(0x26, 0x18, 0x18, 0x1B));
    }

    private static Brush StrokeBrush()
    {
        return ResourceBrush("CardStrokeColorDefaultBrush", Windows.UI.Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF));
    }

    private static Brush SecondaryBrush()
    {
        return ResourceBrush("TextFillColorSecondaryBrush", Windows.UI.Color.FromArgb(0xD0, 0xD8, 0xD8, 0xD8));
    }

    private static Brush LayerBrush()
    {
        return ResourceBrush("LayerFillColorDefaultBrush", Windows.UI.Color.FromArgb(0x15, 0xFF, 0xFF, 0xFF));
    }

    private static Brush CreateHeroBrush()
    {
        return new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(1, 1),
            GradientStops =
            {
                new GradientStop { Color = Windows.UI.Color.FromArgb(0x29, 0x4F, 0x7D, 0xFF), Offset = 0 },
                new GradientStop { Color = Windows.UI.Color.FromArgb(0x1D, 0x23, 0xA3, 0x9B), Offset = 0.55 },
                new GradientStop { Color = Windows.UI.Color.FromArgb(0x18, 0x30, 0x30, 0x30), Offset = 1 }
            }
        };
    }

    private static Brush ResourceBrush(string key, Windows.UI.Color fallback)
    {
        return Application.Current.Resources.TryGetValue(key, out var value) && value is Brush brush
            ? brush
            : new SolidColorBrush(fallback);
    }
}
