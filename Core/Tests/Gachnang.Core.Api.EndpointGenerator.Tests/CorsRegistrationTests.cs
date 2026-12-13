using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Guards the CORS registration contract: origins come from configuration, the wildcard never applies implicitly
///     outside Development, and an <c>environment</c> value in configuration cannot spoof the Development decision - only
///     the host environment decides.
/// </summary>
public sealed class CorsRegistrationTests
{
    /// <summary>A known proxy keeps the forwarded-headers guard out of these CORS assertions.</summary>
    private const string TrustedProxy = "ProxyOption:KnownProxies:0";

    /// <summary>An unconfigured production host must fail when the cors options are resolved, never default to wildcard.</summary>
    [Fact]
    public void Unconfigured_origins_outside_development_fail_startup()
    {
        WebApplicationBuilder builder = CreateRegisteredBuilder(
            Environments.Production,
            new(StringComparer.Ordinal) { [TrustedProxy] = "10.0.0.1" });

        InvalidOperationException exception
            = Assert.Throws<InvalidOperationException>(() => ResolveCorsOptions(builder));
        Assert.Contains("CorsOption:Origins", exception.Message);
    }

    /// <summary>
    ///     An <c>environment: Development</c> value in configuration while the host really is Production must not open
    ///     wildcard CORS.
    /// </summary>
    [Fact]
    public void Config_environment_name_cannot_open_wildcard_cors_on_a_production_host()
    {
        WebApplicationBuilder builder = CreateRegisteredBuilder(
            Environments.Production,
            new(StringComparer.Ordinal) { ["environment"] = Environments.Development });

        Assert.Throws<InvalidOperationException>(() => ResolveCorsOptions(builder));
    }

    /// <summary>Development without configured origins keeps the wildcard policy.</summary>
    [Fact]
    public void Unconfigured_origins_in_development_use_the_wildcard()
    {
        CorsPolicy policy = ResolveCorsOptions(CreateRegisteredBuilder(Environments.Development, null))
            .GetPolicy("default")!;

        Assert.Contains("*", policy.Origins, StringComparer.Ordinal);
        Assert.Contains("*", policy.Methods, StringComparer.Ordinal);
        Assert.Contains("*", policy.Headers, StringComparer.Ordinal);
    }

    /// <summary>Configured origins are used verbatim and replace the wildcard.</summary>
    [Fact]
    public void Configured_origins_replace_the_wildcard()
    {
        CorsPolicy policy = ResolveCorsOptions(
                CreateRegisteredBuilder(
                    Environments.Development,
                    new(StringComparer.Ordinal) { ["CorsOption:Origins:0"] = "https://localhost:8080" }))
            .GetPolicy("default")!;

        Assert.Equal(["https://localhost:8080"], policy.Origins);
        Assert.Contains("*", policy.Methods, StringComparer.Ordinal);
    }

    /// <summary>An entry that is neither an absolute origin nor the wildcard fails startup instead of matching no browser.</summary>
    [Fact]
    public void Invalid_origin_entry_fails_startup()
    {
        Assert.Throws<InvalidOperationException>(() => CreateRegisteredBuilder(
            Environments.Development,
            new(StringComparer.Ordinal) { ["CorsOption:Origins:0"] = "localhost:8080" }));
    }

    /// <summary>A '*' entry is the explicit escape hatch and keeps the wildcard even on a production host.</summary>
    [Fact]
    public void Explicit_wildcard_entry_applies_outside_development()
    {
        CorsPolicy policy = ResolveCorsOptions(
                CreateRegisteredBuilder(
                    Environments.Production,
                    new(StringComparer.Ordinal) { [TrustedProxy] = "10.0.0.1", ["CorsOption:Origins:0"] = "*" }))
            .GetPolicy("default")!;

        Assert.Contains("*", policy.Origins, StringComparer.Ordinal);
    }

    /// <summary>A path in an origin can never match the browser's Origin header, so it is rejected at startup.</summary>
    [Fact]
    public void Origin_with_a_path_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => CreateRegisteredBuilder(
            Environments.Development,
            new(StringComparer.Ordinal) { ["CorsOption:Origins:0"] = "https://a.example.com/path" }));
    }

    /// <summary>
    ///     An entry that differs from the canonical serialization a browser sends - explicit default port, trailing
    ///     slash, credentials or fragment - would be stored verbatim and could never match, so registration rejects it.
    /// </summary>
    [Theory]
    [InlineData("https://example.com:443")]
    [InlineData("https://example.com/")]
    [InlineData("http://example.com:80")]
    [InlineData("https://user@example.com")]
    [InlineData("https://example.com#frag")]
    public void NonCanonical_origin_entry_fails_startup(string origin)
    {
        Assert.Throws<InvalidOperationException>(() => CreateRegisteredBuilder(
            Environments.Development,
            new(StringComparer.Ordinal) { ["CorsOption:Origins:0"] = origin }));
    }

    /// <summary>An uppercase entry is accepted and normalized, because the framework lowercases origins before matching.</summary>
    [Fact]
    public void Uppercase_origin_entry_is_normalized()
    {
        CorsPolicy policy = ResolveCorsOptions(
                CreateRegisteredBuilder(
                    Environments.Development,
                    new(StringComparer.Ordinal) { ["CorsOption:Origins:0"] = "HTTPS://Localhost:8080" }))
            .GetPolicy("default")!;

        Assert.Equal(["https://localhost:8080"], policy.Origins);
        Assert.True(policy.IsOriginAllowed("https://localhost:8080"));
    }

    /// <summary>Blank entries are dropped, not bound as an origin that silently matches nothing.</summary>
    [Fact]
    public void Blank_origin_entries_are_dropped()
    {
        CorsPolicy policy = ResolveCorsOptions(
                CreateRegisteredBuilder(
                    Environments.Development,
                    new(StringComparer.Ordinal)
                    {
                        ["CorsOption:Origins:0"] = string.Empty, ["CorsOption:Origins:1"] = "https://api.example.com",
                    }))
            .GetPolicy("default")!;

        Assert.Equal(["https://api.example.com"], policy.Origins);
    }

    internal static WebApplicationBuilder CreateRegisteredBuilder(
        string environment,
        Dictionary<string, string?>? settings)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { EnvironmentName = environment });
        if (settings is not null)
        {
            builder.Configuration.AddInMemoryCollection(settings);
        }

        builder.Services.AddGachnangCoreApi();
        return builder;
    }

    private static CorsOptions ResolveCorsOptions(WebApplicationBuilder builder)
    {
        using ServiceProvider provider = builder.Services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<CorsOptions>>().Value;
    }
}
