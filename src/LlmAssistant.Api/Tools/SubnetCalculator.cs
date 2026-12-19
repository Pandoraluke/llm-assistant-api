using System.Net;
using System.Net.Sockets;

namespace LlmAssistant.Api.Tools;

public sealed record SubnetInfo(
    string Cidr,
    string NetworkAddress,
    string BroadcastAddress,
    string SubnetMask,
    string FirstUsableHost,
    string LastUsableHost,
    long UsableHosts);

/// <summary>IPv4 subnet maths. Kept separate from the tool so it is easy to unit test.</summary>
public static class SubnetCalculator
{
    public static SubnetInfo Calculate(string cidr)
    {
        if (string.IsNullOrWhiteSpace(cidr))
        {
            throw new FormatException("CIDR is empty. Use a value like 192.168.1.0/24.");
        }

        var parts = cidr.Trim().Split('/');
        if (parts.Length != 2)
        {
            throw new FormatException("Use CIDR notation, for example 192.168.1.0/24.");
        }

        if (!IPAddress.TryParse(parts[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new FormatException("Only valid IPv4 addresses are supported.");
        }

        if (!int.TryParse(parts[1], out var prefix) || prefix is < 0 or > 32)
        {
            throw new FormatException("Prefix length must be between 0 and 32.");
        }

        uint address = ToUInt32(ip);
        uint mask = prefix == 0 ? 0u : uint.MaxValue << (32 - prefix);
        uint network = address & mask;
        uint broadcast = network | ~mask;

        // /31 point-to-point links (RFC 3021) and /32 single hosts have no separate network and broadcast address.
        (uint first, uint last, long usable) = prefix switch
        {
            32 => (network, network, 1L),
            31 => (network, broadcast, 2L),
            _ => (network + 1, broadcast - 1, (1L << (32 - prefix)) - 2)
        };

        return new SubnetInfo(
            $"{ToIp(network)}/{prefix}",
            ToIp(network),
            ToIp(broadcast),
            ToIp(mask),
            ToIp(first),
            ToIp(last),
            usable);
    }

    private static uint ToUInt32(IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }

    private static string ToIp(uint value)
        => new IPAddress(new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value }).ToString();
}
