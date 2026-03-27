namespace AirPlayReceiver.Models;

public sealed class UxPlayLaunchOptions
{
    public required string ExecutablePath { get; init; }

    public required string DeviceName { get; init; }

    public bool AppendHostName { get; init; } = true;

    public bool UsePinAuthentication { get; init; }

    public string Password { get; init; } = string.Empty;

    public bool UseLowLatencyMirror { get; init; } = true;

    public bool PreferDirect3D12Sink { get; init; } = true;

    public IReadOnlyList<string> AdditionalArguments { get; init; } = Array.Empty<string>();
}
