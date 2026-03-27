using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace AirPlayReceiver.Services;

public sealed class NetworkInfoService
{
    public IReadOnlyList<string> GetIpv4Addresses()
    {
        return NetworkInterface
            .GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up)
            .Where(adapter => adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
            .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
            .Select(address => address.Address.ToString())
            .Where(address => !address.StartsWith("169.254.", StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(address => address)
            .ToArray();
    }
}
