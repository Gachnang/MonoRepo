using System.Globalization;
using System.Security.Claims;
using Gachnang.Core.Caching;
using Gachnang.Core.Identity;
using Gachnang.Core.Persistence;
using Gachnang.Core.Persistence.Extensions;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// ReSharper disable UnusedMember.Global Reason: Core-Library
// ReSharper disable MemberCanBeProtected.Global Reason: Core-Library
// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core;

/// <summary>Defines a base global setup for the test project.</summary>
public abstract class AbstractGlobalSetup
{
    /// <summary>Gets first unique identifier for a user, initialized with a new UserId instance.</summary>
    public UserId UserIdOne { get; } = new(Guid.Parse("f1a4b605-3402-4c75-b8cd-a3172bbef650"));

    /// <summary>Gets second unique identifier for a user, initialized with a new UserId instance.</summary>
    public UserId UserIdTwo { get; } = new(Guid.Parse("f1a4b605-3402-4c75-b8cd-a3172bbef651"));

    /// <summary>Gets third unique identifier for a user, initialized with a new UserId instance.</summary>
    public UserId UserIdThree { get; } = new(Guid.Parse("f1a4b605-3402-4c75-b8cd-a3172bbef652"));

    /// <summary>
    ///     Provides a read-only list of user IDs. The list contains <see cref="UserIdOne" />, <see cref="UserIdTwo" />
    ///     and <see cref="UserIdThree" />.
    /// </summary>
    public IReadOnlyList<UserId> UserIds => [UserIdOne, UserIdTwo, UserIdThree];

    /// <summary>Gets first unique identifier for a tenant. Initialized with a new TenantId instance.</summary>
    public TenantId TenantIdOne { get; } = new(Guid.Parse("a51d4f12-5b5c-4678-9bfa-dca3a2120050"));

    /// <summary>Gets second unique identifier for a tenant. Initialized with a new TenantId instance.</summary>
    public TenantId TenantIdTwo { get; } = new(Guid.Parse("a51d4f12-5b5c-4678-9bfa-dca3a2120051"));

    /// <summary>Gets third unique identifier for a tenant. Initialized with a new TenantId instance.</summary>
    public TenantId TenantIdThree { get; } = new(Guid.Parse("a51d4f12-5b5c-4678-9bfa-dca3a2120052"));

    /// <summary>
    ///     Provides a read-only list of tenant IDs. The list contains <see cref="TenantIdOne" />,
    ///     <see cref="TenantIdTwo" /> and <see cref="TenantIdThree" />.
    /// </summary>
    public IReadOnlyList<TenantId> TenantIds => [TenantIdOne, TenantIdTwo, TenantIdThree];

    /// <summary>Creates a configuration object using an optional action to populate a dictionary with string key-value pairs.</summary>
    /// <param name="configurationConfigure">
    ///     An optional action that allows customization of the dictionary with key-value
    ///     pairs.
    /// </param>
    public static IConfiguration CreateConfiguration(Action<Dictionary<string, string?>>? configurationConfigure = null)
    {
        Dictionary<string, string?> dictionary = new(StringComparer.Ordinal);
        configurationConfigure?.Invoke(dictionary);

        return new ConfigurationBuilder().AddInMemoryCollection(dictionary).Build();
    }

    /// <summary>Creates a configuration object with a default connection string and optional additional settings.</summary>
    /// <param name="defaultConnectionString">
    ///     Specifies the default connection string to be included in the configuration.
    ///     <para>
    ///         This connection string is added to the configuration dictionary with the key
    ///         "ConnectionStrings:DefaultConnection" and will be used by
    ///         <see cref="ServiceCollectionExtensions.AddDbContextForTesting{TDbContext}" />.
    ///     </para>
    /// </param>
    /// <param name="configurationConfigure">
    ///     Allows for additional configuration settings to be applied to the configuration
    ///     dictionary.
    /// </param>
    /// <returns>Returns an IConfiguration object containing the specified settings.</returns>
    public static IConfiguration CreateConfiguration(
        string defaultConnectionString,
        Action<Dictionary<string, string?>>? configurationConfigure = null)
    {
        return CreateConfiguration(dictionary =>
        {
            dictionary.Add("ConnectionStrings:DefaultConnection", defaultConnectionString);
            configurationConfigure?.Invoke(dictionary);
        });
    }

    /// <summary>Creates a service provider using the provided configuration and optional service collection configuration.</summary>
    /// <param name="configuration">The configuration object provides settings and options for the service provider.</param>
    /// <param name="serviceCollectionConfigure">
    ///     An optional action to configure the service collection before building the
    ///     provider.
    /// </param>
    public static ServiceProvider CreateServiceProvider(
        IConfiguration configuration,
        Action<ServiceCollection>? serviceCollectionConfigure = null)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(configuration);

        // Every unit of work requires a cache transaction. Registered before the module registrations, which only add
        // their cache as a fallback and therefore never override this one: without an explicit override below, tests run
        // with an always-miss cache whose writes are dropped.
        services.AddScoped<NullCache>();
        services.AddScoped<ICache>(static sp => sp.GetRequiredService<NullCache>());
        services.AddScoped<ICacheTransaction>(static sp => sp.GetRequiredService<NullCache>());

        serviceCollectionConfigure?.Invoke(services);

        return services.BuildServiceProvider();
    }

    /// <summary>Creates a service provider using optional configuration actions for settings and service collection.</summary>
    /// <param name="configurationConfigure">
    ///     Allows customization of application settings through a dictionary of key-value
    ///     pairs.
    /// </param>
    /// <param name="serviceCollectionConfigure">
    ///     An optional action to configure the service collection before building the
    ///     provider.
    /// </param>
    public static ServiceProvider CreateServiceProvider(
        Action<Dictionary<string, string?>>? configurationConfigure = null,
        Action<ServiceCollection>? serviceCollectionConfigure = null)
    {
        return CreateServiceProvider(CreateConfiguration(configurationConfigure), serviceCollectionConfigure);
    }

    /// <summary>Creates a service provider using a specified connection string and optional configuration actions.</summary>
    /// <param name="defaultConnectionString">
    ///     Specifies the default connection string to be included in the configuration.
    ///     <para>
    ///         This connection string is added to the configuration dictionary with the key
    ///         "ConnectionStrings:DefaultConnection" and will be used by
    ///         <see cref="ServiceCollectionExtensions.AddDbContextForTesting{TDbContext}" />.
    ///     </para>
    /// </param>
    /// <param name="configurationConfigure">Allows customization of the configuration settings through a provided action.</param>
    /// <param name="serviceCollectionConfigure">
    ///     An optional action to configure the service collection before building the
    ///     provider.
    /// </param>
    public static ServiceProvider CreateServiceProvider(
        string defaultConnectionString,
        Action<Dictionary<string, string?>>? configurationConfigure = null,
        Action<ServiceCollection>? serviceCollectionConfigure = null)
    {
        return CreateServiceProvider(
            CreateConfiguration(defaultConnectionString, configurationConfigure),
            serviceCollectionConfigure);
    }

    /// <summary>Creates a ClaimsPrincipal object with optional user and tenant identifiers.</summary>
    /// <param name="userId">An optional identifier representing the user.</param>
    /// <param name="tenantId">An optional identifier representing the tenant.</param>
    /// <param name="impersonatorUserId">An optional identifier representing the user who is impersonating the user.</param>
    /// <param name="impersonatorTenantId">An optional identifier representing the tenant who is impersonating the user.</param>
    public static ClaimsPrincipal CreateClaimsPrincipal(
        UserId? userId = null,
        TenantId? tenantId = null,
        UserId? impersonatorUserId = null,
        TenantId? impersonatorTenantId = null)
    {
        List<Claim> claims = new(2);

        if (userId.HasValue)
        {
            claims.Add(new(GachnangClaimTypes.UserId, userId.Value.ToString(null, CultureInfo.InvariantCulture)));
        }

        if (tenantId.HasValue)
        {
            claims.Add(new(GachnangClaimTypes.TenantId, tenantId.Value.ToString(null, CultureInfo.InvariantCulture)));
        }

        if (impersonatorUserId.HasValue)
        {
            claims.Add(
                new(
                    GachnangClaimTypes.ImpersonatorUserId,
                    impersonatorUserId.Value.ToString(null, CultureInfo.InvariantCulture)));
        }

        if (impersonatorTenantId.HasValue)
        {
            claims.Add(
                new(
                    GachnangClaimTypes.ImpersonatorTenantId,
                    impersonatorTenantId.Value.ToString(null, CultureInfo.InvariantCulture)));
        }

        return new(new ClaimsIdentity(claims));
    }
}
