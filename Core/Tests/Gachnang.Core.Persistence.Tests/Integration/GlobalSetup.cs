using Gachnang.Core.Data;
using Gachnang.Core.Extensions;
using Gachnang.Core.Persistence.Extensions;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Integration;

/// <summary>Global setup for the test project, providing static user and tenant IDs for test fixtures.</summary>
public static class GlobalSetup
{
    /// <summary>The first user ID for test fixtures.</summary>
    public static UserId UserIdOne { get; } = new(Guid.Parse("f1a4b605-3402-4c75-b8cd-a3172bbef650"));

    /// <summary>The second user ID for test fixtures.</summary>
    public static UserId UserIdTwo { get; } = new(Guid.Parse("f1a4b605-3402-4c75-b8cd-a3172bbef651"));

    /// <summary>The third user ID for test fixtures.</summary>
    public static UserId UserIdThree { get; } = new(Guid.Parse("f1a4b605-3402-4c75-b8cd-a3172bbef652"));

    /// <summary>The collection of all test user IDs.</summary>
    public static IReadOnlyList<UserId> UserIds => [UserIdOne, UserIdTwo, UserIdThree];

    /// <summary>The first tenant ID for test fixtures.</summary>
    public static TenantId TenantIdOne { get; } = new(Guid.Parse("a51d4f12-5b5c-4678-9bfa-dca3a2120050"));

    /// <summary>The second tenant ID for test fixtures.</summary>
    public static TenantId TenantIdTwo { get; } = new(Guid.Parse("a51d4f12-5b5c-4678-9bfa-dca3a2120051"));

    /// <summary>The third tenant ID for test fixtures.</summary>
    public static TenantId TenantIdThree { get; } = new(Guid.Parse("a51d4f12-5b5c-4678-9bfa-dca3a2120052"));

    /// <summary>The collection of all test tenant IDs.</summary>
    public static IReadOnlyList<TenantId> TenantIds => [TenantIdOne, TenantIdTwo, TenantIdThree];

    /// <summary>Provides access to a service provider and creates its database unless opted out.</summary>
    /// <param name="connectionString">The connection string to the database under test.</param>
    /// <param name="serviceCollectionConfigure">
    ///     An optional action to configure the service collection before building the
    ///     provider.
    /// </param>
    /// <param name="configurationConfigure">Allows customization of configuration settings through a provided action.</param>
    /// <param name="ensureDbCreated">
    ///     If true, the schema of <see cref="TestDbContext" /> is created on the shared instance
    ///     before the provider is returned.
    /// </param>
    internal static async Task<ServiceProvider> GetServiceProviderAsync(
        string connectionString,
        Action<IServiceCollection>? serviceCollectionConfigure = null,
        Action<Dictionary<string, string?>>? configurationConfigure = null,
        bool ensureDbCreated = true)
    {
        ServiceProvider serviceProvider = AbstractGlobalSetup.CreateServiceProvider(
            connectionString,
            configurationConfigure,
            sc =>
            {
                sc.AddLogging();
                sc.AddGachnangCorePersistence();
                sc.AddGachnangDbContext<TestDbContext>();
                sc.AddDbContextForTesting<TestDbContext>();

                sc.AddScoped<TestUnitOfWork>();

                serviceCollectionConfigure?.Invoke(sc);
            });

        if (ensureDbCreated)
        {
            await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
            TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
            await context.Database.EnsureCreatedAsync();
        }

        return serviceProvider;
    }
}
