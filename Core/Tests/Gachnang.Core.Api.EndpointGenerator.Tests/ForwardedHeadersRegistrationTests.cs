using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Guards the forwarded-headers registration contract: outside Development the proxies must be declared,
///     entries accept addresses and CIDR networks, anything else fails startup, and only loopback stays
///     trusted implicitly.
/// </summary>
public sealed class ForwardedHeadersRegistrationTests
{
    /// <summary>An unconfigured production host must fail startup instead of trusting forwarded headers implicitly.</summary>
    [Fact]
    public void Unconfigured_proxies_outside_development_fail_startup()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            ResolveForwardedHeaders(CorsRegistrationTests.CreateRegisteredBuilder(Environments.Production, [])));

        Assert.Contains("ProxyOption:KnownProxies", exception.Message);
    }

    /// <summary>An entry that is neither an address nor a CIDR network fails startup, not silently untrusted.</summary>
    [Fact]
    public void Invalid_proxy_entry_fails_startup()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            ResolveForwardedHeaders(CorsRegistrationTests.CreateRegisteredBuilder(
                Environments.Production,
                new Dictionary<string, string?> { ["ProxyOption:KnownProxies:0"] = "not-a-proxy" })));

        Assert.Contains("not-a-proxy", exception.Message);
    }

    /// <summary>
    ///     Address shorthands parse to addresses nobody meant to trust ('172.16' becomes 172.0.0.16, the octal
    ///     '010.1.1.1' becomes 8.1.1.1), so only the canonical written form is accepted.
    /// </summary>
    [Theory]
    [InlineData("172.16")]
    [InlineData("172.16.0")]
    [InlineData("010.1.1.1")]
    public void Shorthand_proxy_entry_fails_startup(string shorthand)
    {
        Assert.Throws<InvalidOperationException>(() =>
            ResolveForwardedHeaders(CorsRegistrationTests.CreateRegisteredBuilder(
                Environments.Production,
                new Dictionary<string, string?> { ["ProxyOption:KnownProxies:0"] = shorthand })));
    }

    /// <summary>Declared addresses and CIDR networks become the trusted set on top of loopback.</summary>
    [Fact]
    public void Declared_proxies_are_trusted_beyond_loopback()
    {
        ForwardedHeadersOptions options = ResolveForwardedHeaders(
            CreateBuilderWithProxies(
                Environments.Production,
                new Dictionary<string, string?>
                {
                    ["ProxyOption:KnownProxies:0"] = "10.20.30.40",
                    ["ProxyOption:KnownProxies:1"] = "192.168.0.0/16"
                }));

        Assert.Contains(new IPNetwork(IPAddress.Parse("10.20.30.40"), 32), options.KnownIPNetworks);
        Assert.Contains(new IPNetwork(IPAddress.Parse("192.168.0.0"), 16), options.KnownIPNetworks);
        Assert.Contains(IPAddress.Loopback, options.KnownProxies);
        Assert.Equal(
            ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
            options.ForwardedHeaders);
    }

    /// <summary>The framework's implicit private-network trust is cleared; without declarations only loopback remains.</summary>
    [Fact]
    public void Without_declarations_only_loopback_stays_trusted()
    {
        ForwardedHeadersOptions options = ResolveForwardedHeaders(
            CorsRegistrationTests.CreateRegisteredBuilder(Environments.Development, null));

        Assert.Empty(options.KnownIPNetworks);
        Assert.Contains(IPAddress.Loopback, options.KnownProxies);
    }

    private static WebApplicationBuilder CreateBuilderWithProxies(
        string environment,
        Dictionary<string, string?> settings)
    {
        // the CORS guard shares the environment: keep it satisfied so these assertions isolate the proxy contract
        settings["CorsOption:Origins:0"] = "*";
        return CorsRegistrationTests.CreateRegisteredBuilder(environment, settings);
    }

    private static ForwardedHeadersOptions ResolveForwardedHeaders(WebApplicationBuilder builder)
    {
        using ServiceProvider provider = builder.Services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
    }
}