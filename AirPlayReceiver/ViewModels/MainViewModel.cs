using System.Text;
using Microsoft.UI.Dispatching;

namespace AirPlayReceiver.ViewModels;

public partial class MainViewModel : BaseViewModel, IDisposable
{
    private readonly AppSettingsService settingsService;
    private readonly NetworkInfoService networkInfoService;
    private readonly UxPlayService uxPlayService;
    private readonly DispatcherQueue dispatcherQueue;
    private readonly StringBuilder logBuilder = new();

    private bool isInitialized;

    public MainViewModel(
        AppSettingsService settingsService,
        NetworkInfoService networkInfoService,
        UxPlayService uxPlayService)
    {
        this.settingsService = settingsService;
        this.networkInfoService = networkInfoService;
        this.uxPlayService = uxPlayService;
        dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        Title = "AirPlay Receiver";
        Subtitle = "Mirror an iPhone or iPad to this Windows PC through a WinUI shell around UxPlay.";
        DeviceName = "Room Display";
        UseLowLatencyMirror = true;
        PreferDirect3D12Sink = true;
        var preferredBackendPath = ResolvePreferredBackendPath();
        var setupScriptCandidate = ResolveSetupScriptCandidate();

        RecommendedBackendPath = preferredBackendPath ?? UxPlayService.DefaultInstalledPath;
        SettingsFilePath = settingsService.SettingsFilePath;
        HasSetupScript = !string.IsNullOrWhiteSpace(setupScriptCandidate);
        SetupScriptPath = HasSetupScript
            ? setupScriptCandidate
            : "Bundled runtime included. No setup script is required.";
        StatusTitle = "Backend required";
        StatusMessage = "Select uxplay.exe or run the setup script before starting the receiver.";
        PrimaryEndpoint = "Detecting network...";
        AllEndpoints = "Join the iPhone and this PC to the same Wi-Fi.";
        LogText = "No receiver logs yet.";

        uxPlayService.OutputReceived += OnOutputReceived;
        uxPlayService.ProcessExited += OnProcessExited;
    }

    [ObservableProperty]
    public partial string DeviceName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool AppendHostName { get; set; } = true;

    [ObservableProperty]
    public partial bool UsePinAuthentication { get; set; }

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool UseLowLatencyMirror { get; set; }

    [ObservableProperty]
    public partial bool PreferDirect3D12Sink { get; set; }

    [ObservableProperty]
    public partial string BackendPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AdvancedArguments { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PrimaryEndpoint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AllEndpoints { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string BackendHealth { get; set; } = "Missing";

    [ObservableProperty]
    public partial string BackendSummary { get; set; } = "uxplay.exe is not configured";

    [ObservableProperty]
    public partial string LogText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsReceiverRunning { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string SettingsFilePath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SetupScriptPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RecommendedBackendPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasSetupScript { get; set; }

    public string AdvertisedDeviceName => AppendHostName
        ? $"{DeviceName}@{Environment.MachineName}"
        : DeviceName;

    public string ConnectionStepsText =>
        $"1. Put the iPhone and this PC on the same Wi-Fi.\n" +
        $"2. Open Control Center > Screen Mirroring.\n" +
        $"3. Choose {AdvertisedDeviceName}.\n" +
        "4. Accept the PIN or password if you enabled protection.";

    public async Task InitializeAsync()
    {
        if (isInitialized)
        {
            return;
        }

        isInitialized = true;

        var settings = await settingsService.LoadAsync();
        ApplySettings(settings);
        await RefreshNetworkAsync();

        AppendLog("AirPlay Receiver is ready.");
        AppendLog($"Expected backend path: {RecommendedBackendPath}");
    }

    [RelayCommand(CanExecute = nameof(CanSaveSettings))]
    private async Task SaveSettingsAsync()
    {
        IsBusy = true;

        try
        {
            await PersistSettingsAsync();
            AppendLog($"Settings saved to {SettingsFilePath}");

            if (!IsReceiverRunning)
            {
                StatusTitle = "Settings saved";
                StatusMessage = "The receiver can be started when uxplay.exe is available.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartReceiver))]
    private async Task StartReceiverAsync()
    {
        IsBusy = true;

        try
        {
            var launchOptions = BuildLaunchOptions();
            await PersistSettingsAsync();

            var commandPreview = await uxPlayService.StartAsync(launchOptions);

            IsReceiverRunning = true;
            StatusTitle = "Receiver live";
            StatusMessage = $"Waiting for Screen Mirroring on {AdvertisedDeviceName}.";

            AppendLog($"Started receiver: {commandPreview}");
        }
        catch (Exception ex)
        {
            IsReceiverRunning = false;
            StatusTitle = "Start failed";
            StatusMessage = ex.Message;
            AppendLog($"Start failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStopReceiver))]
    private async Task StopReceiverAsync()
    {
        IsBusy = true;

        try
        {
            await uxPlayService.StopAsync();
            IsReceiverRunning = false;
            StatusTitle = "Receiver stopped";
            StatusMessage = "The receiver is offline. Start it again to accept a new AirPlay session.";
            AppendLog("Receiver stopped by the app.");
        }
        catch (Exception ex)
        {
            StatusTitle = "Stop failed";
            StatusMessage = ex.Message;
            AppendLog($"Stop failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRefreshNetwork))]
    private Task RefreshNetworkAsync()
    {
        var addresses = networkInfoService.GetIpv4Addresses();
        var primary = addresses.FirstOrDefault() ?? "No IPv4 address detected";

        PrimaryEndpoint = primary;
        AllEndpoints = addresses.Count == 0
            ? "Connect this PC to Wi-Fi or Ethernet."
            : string.Join(" | ", addresses);

        if (!IsReceiverRunning && File.Exists(ResolveBackendPath()))
        {
            StatusTitle = "Ready to receive";
            StatusMessage = $"Start the receiver, then choose {AdvertisedDeviceName} from Screen Mirroring.";
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private void ClearLogs()
    {
        logBuilder.Clear();
        LogText = "No receiver logs yet.";
    }

    public async Task PersistSettingsAsync()
    {
        await settingsService.SaveAsync(new ReceiverSettings
        {
            DeviceName = DeviceName.Trim(),
            AppendHostName = AppendHostName,
            UsePinAuthentication = UsePinAuthentication,
            Password = Password.Trim(),
            UseLowLatencyMirror = UseLowLatencyMirror,
            PreferDirect3D12Sink = PreferDirect3D12Sink,
            BackendPath = BackendPath.Trim(),
            AdvancedArguments = AdvancedArguments.Trim()
        });

        RefreshBackendState();
    }

    public void Dispose()
    {
        uxPlayService.OutputReceived -= OnOutputReceived;
        uxPlayService.ProcessExited -= OnProcessExited;
        uxPlayService.Dispose();
    }

    partial void OnDeviceNameChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            DeviceName = "Room Display";
            return;
        }

        OnPropertyChanged(nameof(AdvertisedDeviceName));
        OnPropertyChanged(nameof(ConnectionStepsText));
    }

    partial void OnAppendHostNameChanged(bool value)
    {
        OnPropertyChanged(nameof(AdvertisedDeviceName));
        OnPropertyChanged(nameof(ConnectionStepsText));
    }

    partial void OnBackendPathChanged(string value)
    {
        RefreshBackendState();
        StartReceiverCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsReceiverRunningChanged(bool value)
    {
        RefreshBackendState();
        StartReceiverCommand.NotifyCanExecuteChanged();
        StopReceiverCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        SaveSettingsCommand.NotifyCanExecuteChanged();
        StartReceiverCommand.NotifyCanExecuteChanged();
        StopReceiverCommand.NotifyCanExecuteChanged();
        RefreshNetworkCommand.NotifyCanExecuteChanged();
    }

    private void ApplySettings(ReceiverSettings settings)
    {
        DeviceName = string.IsNullOrWhiteSpace(settings.DeviceName) ? "Room Display" : settings.DeviceName;
        AppendHostName = settings.AppendHostName;
        UsePinAuthentication = settings.UsePinAuthentication;
        Password = settings.Password ?? string.Empty;
        UseLowLatencyMirror = settings.UseLowLatencyMirror;
        PreferDirect3D12Sink = settings.PreferDirect3D12Sink;
        AdvancedArguments = settings.AdvancedArguments ?? string.Empty;
        BackendPath = ResolveConfiguredBackendPath(settings.BackendPath ?? string.Empty);

        RefreshBackendState();
    }

    private UxPlayLaunchOptions BuildLaunchOptions()
    {
        var resolvedBackendPath = ResolveBackendPath();

        if (!File.Exists(resolvedBackendPath))
        {
            throw new FileNotFoundException(
                "uxplay.exe was not found. Run the setup script or browse to the executable first.",
                resolvedBackendPath);
        }

        if (UsePinAuthentication && !string.IsNullOrWhiteSpace(Password))
        {
            throw new InvalidOperationException("Choose either one-time PIN pairing or a fixed password, not both.");
        }

        return new UxPlayLaunchOptions
        {
            ExecutablePath = resolvedBackendPath,
            DeviceName = DeviceName.Trim(),
            AppendHostName = AppendHostName,
            UsePinAuthentication = UsePinAuthentication,
            Password = Password.Trim(),
            UseLowLatencyMirror = UseLowLatencyMirror,
            PreferDirect3D12Sink = PreferDirect3D12Sink,
            AdditionalArguments = SplitAdvancedArguments(AdvancedArguments)
        };
    }

    private static IReadOnlyList<string> SplitAdvancedArguments(string rawValue)
    {
        return rawValue
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
    }

    private string ResolveConfiguredBackendPath(string configuredPath)
    {
        if (File.Exists(configuredPath))
        {
            return configuredPath;
        }

        foreach (var bundledPath in GetBundledBackendCandidates())
        {
            if (File.Exists(bundledPath))
            {
                return bundledPath;
            }
        }

        if (File.Exists(RecommendedBackendPath))
        {
            return RecommendedBackendPath;
        }

        return configuredPath;
    }

    private string ResolveBackendPath()
    {
        return ResolveConfiguredBackendPath(BackendPath.Trim());
    }

    private static IReadOnlyList<string> GetBundledBackendCandidates()
    {
        return
        [
            Path.Combine(AppContext.BaseDirectory, "tools", "ucrt64", "bin", "uxplay.exe"),
            Path.Combine(AppContext.BaseDirectory, "tools", "uxplay", "uxplay.exe"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "tools", "ucrt64", "bin", "uxplay.exe")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "tools", "uxplay", "uxplay.exe"))
        ];
    }

    private static string? ResolvePreferredBackendPath()
    {
        foreach (var bundledPath in GetBundledBackendCandidates())
        {
            if (File.Exists(bundledPath))
            {
                return bundledPath;
            }
        }

        return null;
    }

    private static string ResolveSetupScriptCandidate()
    {
        var workspaceScript = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "scripts", "setup-uxplay.ps1"));

        return File.Exists(workspaceScript) ? workspaceScript : string.Empty;
    }

    private void RefreshBackendState()
    {
        var resolvedPath = ResolveBackendPath();
        var exists = File.Exists(resolvedPath);

        BackendHealth = IsReceiverRunning
            ? "Running"
            : exists ? "Ready" : "Missing";

        BackendSummary = IsReceiverRunning
            ? $"Streaming via {resolvedPath}"
            : exists ? resolvedPath : "Run scripts\\setup-uxplay.ps1 or browse to uxplay.exe.";

        OnPropertyChanged(nameof(AdvertisedDeviceName));
        OnPropertyChanged(nameof(ConnectionStepsText));
    }

    private bool CanSaveSettings()
    {
        return !IsBusy;
    }

    private bool CanStartReceiver()
    {
        return !IsBusy && !IsReceiverRunning;
    }

    private bool CanStopReceiver()
    {
        return !IsBusy && IsReceiverRunning;
    }

    private bool CanRefreshNetwork()
    {
        return !IsBusy;
    }

    private void OnOutputReceived(object? sender, string line)
    {
        dispatcherQueue.TryEnqueue(() =>
        {
            AppendLog(line);
        });
    }

    private void OnProcessExited(object? sender, UxPlayProcessExitedEventArgs args)
    {
        dispatcherQueue.TryEnqueue(() =>
        {
            IsReceiverRunning = false;
            StatusTitle = args.WasStoppedByUser ? "Receiver stopped" : "Receiver exited";
            StatusMessage = args.WasStoppedByUser
                ? "The receiver was stopped."
                : $"uxplay.exe exited with code {args.ExitCode}. Check the logs and backend dependencies.";

            AppendLog(args.WasStoppedByUser
                ? "Receiver exited after a stop request."
                : $"Receiver process exited with code {args.ExitCode}.");
        });
    }

    private void AppendLog(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        if (LogText == "No receiver logs yet.")
        {
            logBuilder.Clear();
        }

        logBuilder.Append('[');
        logBuilder.Append(DateTime.Now.ToString("HH:mm:ss"));
        logBuilder.Append("] ");
        logBuilder.AppendLine(line.Trim());

        if (logBuilder.Length > 32000)
        {
            logBuilder.Remove(0, logBuilder.Length - 32000);
        }

        LogText = logBuilder.ToString().TrimEnd();
    }
}
