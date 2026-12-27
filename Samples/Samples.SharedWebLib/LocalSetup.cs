using System.Net;
using Microsoft.AspNetCore.Http;

namespace Samples.SharedWebLib;

/// <summary>
/// Limits interactive installation to direct HTTPS requests on the host.
/// </summary>
static public class LocalSetup
{
    /// <summary>
    /// Checks the listener, peer and requested host before offering installation.
    /// </summary>
    static public bool IsAllowed(HttpContext Context)
    {
        HttpRequest Request = Context.Request;
        string Host = Request.Host.Host.Trim('[', ']');
        return Request.IsHttps && IsLoopback(Context.Connection.LocalIpAddress)
            && IsLoopback(Context.Connection.RemoteIpAddress)
            && (Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || IPAddress.TryParse(Host, out IPAddress Address) && IsLoopback(Address))
            && !Request.Headers.ContainsKey("Forwarded")
            && !Request.Headers.ContainsKey("X-Forwarded-For")
            && !Request.Headers.ContainsKey("X-Forwarded-Host")
            && !Request.Headers.ContainsKey("X-Forwarded-Proto");
    }

    /// <summary>
    /// Recognizes native and IPv4-mapped loopback addresses.
    /// </summary>
    static bool IsLoopback(IPAddress Address)
    {
        return Address != null && IPAddress.IsLoopback(Address.IsIPv4MappedToIPv6 ? Address.MapToIPv4() : Address);
    }
}
