namespace Gachnang.Core;

/// <summary>Defines options for the proxies whose forwarded headers the api trusts.</summary>
public sealed class ProxyOption
{
    /// <summary>
    ///     The addresses and CIDR networks of the proxies to trust, e.g. <c>10.0.0.5</c> or <c>172.16.0.0/12</c>.
    ///     <para>
    ///         Loopback is always trusted. Without entries startup fails outside Development, because untrusted
    ///         forwarded headers mean forged client addresses and a switched-off https redirect.
    ///     </para>
    /// </summary>
    public string[] KnownProxies { get; set; } = [];
}
