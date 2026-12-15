using System.Net;
using System.Net.Sockets;

namespace Aklena.Api.Limits;

public static class ClientAddress
{
    /// <summary>
    /// Where the request came from, as one text per home or server. Behind a proxy, forwarded headers must be on,
    /// or everyone has the proxy's address.
    /// </summary>
    public static string Of(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address.ToString();

        // One home or server gets a whole /64 (the first 8 bytes) and can use any address in it.
        var network = address.GetAddressBytes();
        Array.Clear(network, 8, 8);
        return new IPAddress(network).ToString();
    }
}
