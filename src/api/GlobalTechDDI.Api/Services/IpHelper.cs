using System.Net;
using System.Net.Sockets;
using System.Numerics;

namespace GlobalTechDDI.Api.Services;

public static class IpHelper
{
    // --- IPv4 ---

    public static long Ipv4ToLong(string ip)
    {
        var bytes = IPAddress.Parse(ip.Trim()).GetAddressBytes();
        if (bytes.Length != 4)
            throw new ArgumentException($"Not an IPv4 address: {ip}");
        return ((long)bytes[0] << 24) | ((long)bytes[1] << 16) | ((long)bytes[2] << 8) | bytes[3];
    }

    public static string LongToIpv4(long value)
    {
        return $"{(value >> 24) & 0xFF}.{(value >> 16) & 0xFF}.{(value >> 8) & 0xFF}.{value & 0xFF}";
    }

    public static bool IsValidIpv4(string ip)
    {
        return IPAddress.TryParse(ip?.Trim(), out var addr) && addr.AddressFamily == AddressFamily.InterNetwork;
    }

    public static bool IsValidCidr(int cidr, bool ipv6 = false)
    {
        var max = ipv6 ? 128 : 32;
        return cidr >= 0 && cidr <= max;
    }

    /// <summary>Compute network address from IP + CIDR</summary>
    public static string NetworkAddress(string ip, int cidr)
    {
        var ipLong = Ipv4ToLong(ip);
        var mask = CidrToMask(cidr);
        return LongToIpv4(ipLong & mask);
    }

    /// <summary>Compute broadcast address from IP + CIDR</summary>
    public static string BroadcastAddress(string ip, int cidr)
    {
        var ipLong = Ipv4ToLong(ip);
        var mask = CidrToMask(cidr);
        var wildcard = ~mask & 0xFFFFFFFFL;
        return LongToIpv4((ipLong & mask) | wildcard);
    }

    /// <summary>Default gateway (network + 1)</summary>
    public static string DefaultGateway(string ip, int cidr)
    {
        var net = Ipv4ToLong(NetworkAddress(ip, cidr));
        return LongToIpv4(net + 1);
    }

    /// <summary>Usable host count in subnet</summary>
    public static int HostCount(int cidr)
    {
        if (cidr >= 31) return cidr == 31 ? 2 : 1;
        return (int)((1L << (32 - cidr)) - 2);
    }

    public static long CidrToMask(int cidr)
    {
        if (cidr == 0) return 0;
        return (0xFFFFFFFFL << (32 - cidr)) & 0xFFFFFFFFL;
    }

    /// <summary>Check if two IP ranges overlap</summary>
    public static bool RangesOverlap(long begin1, long end1, long begin2, long end2)
    {
        return begin1 <= end2 && begin2 <= end1;
    }

    /// <summary>Check if IP is within a range</summary>
    public static bool IsInRange(long ip, long rangeBegin, long rangeEnd)
    {
        return ip >= rangeBegin && ip <= rangeEnd;
    }

    /// <summary>Parse CIDR notation "10.0.0.0/24" → (ip, cidr)</summary>
    public static (string ip, int cidr) ParseCidr(string notation)
    {
        var parts = notation.Trim().Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[1], out var cidr))
            throw new ArgumentException($"Invalid CIDR notation: {notation}");
        return (parts[0].Trim(), cidr);
    }

    // --- IPv6 ---

    public static bool IsValidIpv6(string ip)
    {
        return IPAddress.TryParse(ip?.Trim(), out var addr) && addr.AddressFamily == AddressFamily.InterNetworkV6;
    }

    public static string NormalizeIpv6(string ip)
    {
        if (!IPAddress.TryParse(ip?.Trim(), out var addr) || addr.AddressFamily != AddressFamily.InterNetworkV6)
            throw new ArgumentException($"Invalid IPv6 address: {ip}");
        return addr.ToString();
    }

    public static BigInteger Ipv6ToBigInt(string ip)
    {
        var addr = IPAddress.Parse(ip.Trim());
        var bytes = addr.GetAddressBytes();
        // BigInteger needs little-endian + sign byte
        Array.Reverse(bytes);
        var extended = new byte[bytes.Length + 1]; // extra 0 byte for unsigned
        Array.Copy(bytes, extended, bytes.Length);
        return new BigInteger(extended);
    }

    public static string BigIntToIpv6(BigInteger value)
    {
        var bytes = value.ToByteArray();
        var ipBytes = new byte[16];
        // Copy and reverse (BigInteger is little-endian)
        for (int i = 0; i < Math.Min(bytes.Length, 16); i++)
            ipBytes[15 - i] = bytes[i];
        return new IPAddress(ipBytes).ToString();
    }

    // --- Validation ---

    public static bool IsValidIp(string ip)
    {
        return IsValidIpv4(ip) || IsValidIpv6(ip);
    }

    public static bool IsIpv6(string ip)
    {
        return IPAddress.TryParse(ip?.Trim(), out var addr) && addr.AddressFamily == AddressFamily.InterNetworkV6;
    }
}
