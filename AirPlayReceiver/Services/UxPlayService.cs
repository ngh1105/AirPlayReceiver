using System.Diagnostics;
using System.Text;

namespace AirPlayReceiver.Services;

public sealed class UxPlayService : IDisposable
{
    private Process? process;
    private bool stopRequested;

    public const string DefaultInstalledPath = @"C:\msys64\ucrt64\bin\uxplay.exe";

    public event EventHandler<string>? OutputReceived;

    public event EventHandler<UxPlayProcessExitedEventArgs>? ProcessExited;

    public bool IsRunning => process is { HasExited: false };

    public Task<string> StartAsync(UxPlayLaunchOptions options)
    {
        if (IsRunning)
        {
            throw new InvalidOperationException("The receiver is already running.");
        }

        if (!File.Exists(options.ExecutablePath))
        {
            throw new FileNotFoundException("uxplay.exe was not found.", options.ExecutablePath);
        }

        stopRequested = false;

        var arguments = BuildArgumentList(options);
        var startInfo = new ProcessStartInfo
        {
            FileName = options.ExecutablePath,
            WorkingDirectory = Path.GetDirectoryName(options.ExecutablePath) ?? Environment.CurrentDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var executableDirectory = Path.GetDirectoryName(options.ExecutablePath);
        if (!string.IsNullOrWhiteSpace(executableDirectory))
        {
            var currentPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            startInfo.Environment["PATH"] = string.Join(';', new[] { executableDirectory, currentPath });

            ConfigurePortableBackendEnvironment(startInfo, executableDirectory);
        }

        process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        process.OutputDataReceived += OnDataReceived;
        process.ErrorDataReceived += OnDataReceived;
        process.Exited += OnProcessExited;

        if (!process.Start())
        {
            throw new InvalidOperationException("uxplay.exe did not start.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        return Task.FromResult(BuildCommandPreview(options.ExecutablePath, arguments));
    }

    public async Task StopAsync()
    {
        if (process is null)
        {
            return;
        }

        stopRequested = true;

        if (!process.HasExited)
        {
            process.Kill(true);
            await process.WaitForExitAsync();
        }
    }

    public void Dispose()
    {
        try
        {
            if (process is { HasExited: false })
            {
                stopRequested = true;
                process.Kill(true);
                process.WaitForExit(3000);
            }
        }
        catch
        {
        }

        CleanupProcess();
    }

    private static IReadOnlyList<string> BuildArgumentList(UxPlayLaunchOptions options)
    {
        var args = new List<string>
        {
            "-n",
            options.DeviceName
        };

        if (!options.AppendHostName)
        {
            args.Add("-nh");
        }

        if (options.UsePinAuthentication)
        {
            args.Add("-pin");
        }
        else if (!string.IsNullOrWhiteSpace(options.Password))
        {
            args.Add("-pw");
            args.Add(options.Password);
        }

        if (options.UseLowLatencyMirror)
        {
            args.Add("-vsync");
            args.Add("no");
        }

        if (options.PreferDirect3D12Sink)
        {
            args.Add("-vs");
            args.Add("d3d12videosink");
        }

        foreach (var additionalArgument in options.AdditionalArguments)
        {
            args.Add(additionalArgument);
        }

        return args;
    }

    private static string BuildCommandPreview(string executablePath, IReadOnlyList<string> arguments)
    {
        var builder = new StringBuilder();
        builder.Append('"');
        builder.Append(executablePath);
        builder.Append('"');

        foreach (var argument in arguments)
        {
            builder.Append(' ');

            if (argument.Contains(' ', StringComparison.Ordinal))
            {
                builder.Append('"');
                builder.Append(argument);
                builder.Append('"');
            }
            else
            {
                builder.Append(argument);
            }
        }

        return builder.ToString();
    }

    private static void ConfigurePortableBackendEnvironment(ProcessStartInfo startInfo, string executableDirectory)
    {
        var backendRoot = Directory.GetParent(executableDirectory)?.FullName;
        if (string.IsNullOrWhiteSpace(backendRoot))
        {
            return;
        }

        var gstreamerPluginDirectory = Path.Combine(backendRoot, "lib", "gstreamer-1.0");
        var gioModulesDirectory = Path.Combine(backendRoot, "lib", "gio", "modules");
        var gstreamerScanner = Path.Combine(backendRoot, "libexec", "gstreamer-1.0", "gst-plugin-scanner.exe");
        var glibSchemasDirectory = Path.Combine(backendRoot, "share", "glib-2.0", "schemas");

        SetDirectoryVariable(startInfo, "GST_PLUGIN_PATH", gstreamerPluginDirectory);
        SetDirectoryVariable(startInfo, "GST_PLUGIN_PATH_1_0", gstreamerPluginDirectory);
        SetDirectoryVariable(startInfo, "GST_PLUGIN_SYSTEM_PATH", gstreamerPluginDirectory);
        SetDirectoryVariable(startInfo, "GST_PLUGIN_SYSTEM_PATH_1_0", gstreamerPluginDirectory);
        SetDirectoryVariable(startInfo, "GIO_MODULE_DIR", gioModulesDirectory);
        SetDirectoryVariable(startInfo, "GSETTINGS_SCHEMA_DIR", glibSchemasDirectory);
        SetFileVariable(startInfo, "GST_PLUGIN_SCANNER", gstreamerScanner);
        SetFileVariable(startInfo, "GST_PLUGIN_SCANNER_1_0", gstreamerScanner);
    }

    private static void SetDirectoryVariable(ProcessStartInfo startInfo, string name, string path)
    {
        if (Directory.Exists(path))
        {
            startInfo.Environment[name] = path;
        }
    }

    private static void SetFileVariable(ProcessStartInfo startInfo, string name, string path)
    {
        if (File.Exists(path))
        {
            startInfo.Environment[name] = path;
        }
    }

    private void OnDataReceived(object sender, DataReceivedEventArgs args)
    {
        if (!string.IsNullOrWhiteSpace(args.Data))
        {
            OutputReceived?.Invoke(this, args.Data);
        }
    }

    private void OnProcessExited(object? sender, EventArgs args)
    {
        var exitCode = process?.ExitCode ?? -1;
        var wasStoppedByUser = stopRequested;

        CleanupProcess();
        ProcessExited?.Invoke(this, new UxPlayProcessExitedEventArgs(exitCode, wasStoppedByUser));
    }

    private void CleanupProcess()
    {
        if (process is null)
        {
            return;
        }

        process.OutputDataReceived -= OnDataReceived;
        process.ErrorDataReceived -= OnDataReceived;
        process.Exited -= OnProcessExited;
        process.Dispose();
        process = null;
    }
}
