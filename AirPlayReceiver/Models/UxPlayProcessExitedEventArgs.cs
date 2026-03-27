namespace AirPlayReceiver.Models;

public sealed class UxPlayProcessExitedEventArgs : EventArgs
{
    public UxPlayProcessExitedEventArgs(int exitCode, bool wasStoppedByUser)
    {
        ExitCode = exitCode;
        WasStoppedByUser = wasStoppedByUser;
    }

    public int ExitCode { get; }

    public bool WasStoppedByUser { get; }
}
