using Gachnang.Auth.Contexts;
using Gachnang.Core;
using Gachnang.Core.Persistence.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration;

/// <summary>Global setup for the Gachnang.Auth.Persistence integration tests.</summary>
public static class GlobalSetup
{
    /// <summary>Builds a service provider configured for integration testing of the Auth persistence layer.</summary>
    /// <param name="connectionString">The connection string to the database under test.</param>
    /// <param name="serviceCollectionConfigure">Optional DI customization.</param>
    /// <param name="ensureDbCreated">If true, ensures database is created.</param>
    internal static async Task<ServiceProvider> GetServiceProviderAsync(
        string connectionString,
        Action<IServiceCollection>? serviceCollectionConfigure = null,
        bool ensureDbCreated = true)
    {
        ServiceProvider serviceProvider = AbstractGlobalSetup.CreateServiceProvider(
            connectionString,
            dictionary => { dictionary["ConnectionStrings:AuthDbContext"] = connectionString; },
            sc =>
            {
                sc.AddLogging();
                sc.AddGachnangAuthPersistence();
                sc.AddDbContextForTesting<AuthDbContext>();
                serviceCollectionConfigure?.Invoke(sc);
            });

        if (ensureDbCreated)
        {
            await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
            AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
            await context.Database.EnsureCreatedAsync();
        }

        return serviceProvider;
    }
}
