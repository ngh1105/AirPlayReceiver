namespace AirPlayReceiver.Models;

public sealed class ReceiverSettings
{
    public string DeviceName { get; set; } = "Room Display";

    public bool AppendHostName { get; set; } = true;

    public bool UsePinAuthentication { get; set; }

    public string Password { get; set; } = string.Empty;

    public bool UseLowLatencyMirror { get; set; } = true;

    public bool PreferDirect3D12Sink { get; set; } = true;

    public string BackendPath { get; set; } = string.Empty;

    public string AdvancedArguments { get; set; } = string.Empty;
}
