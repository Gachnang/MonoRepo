using Gachnang.Auth.Contexts;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Persistence.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration;

/// <summary>Global setup for the Gachnang.Auth.Application integration tests.</summary>
public static class GlobalSetup
{
    /// <summary>Builds a service provider configured for integration testing of the Auth application layer.</summary>
    /// <param name="connectionString">The connection string to the database under test.</param>
    /// <param name="serviceCollectionConfigure">Optional DI customization.</param>
    /// <param name="ensureDbCreated">If true, ensures database is created.</param>
    /// <param name="configurationConfigure">Optional configuration customization.</param>
    internal static async Task<ServiceProvider> GetServiceProviderAsync(
        string connectionString,
        Action<IServiceCollection>? serviceCollectionConfigure = null,
        bool ensureDbCreated = true,
        Action<Dictionary<string, string?>>? configurationConfigure = null)
    {
        ServiceProvider serviceProvider = AbstractGlobalSetup.CreateServiceProvider(
            connectionString,
            dictionary =>
            {
                dictionary["ConnectionStrings:AuthDbContext"] = connectionString;
                configurationConfigure?.Invoke(dictionary);
            },
            sc =>
            {
                sc.AddLogging();
                sc.AddGachnangAuthPersistence();
                sc.AddGachnangAuthApplication(false);
                sc.AddDbContextForTesting<AuthDbContext>();

                // Integration tests exercise service and persistence logic, not authorisation:
                // register a permissive rights provider (last registration wins) so services with
                // ValidateRightAsync calls work with an authenticated test user.
                sc.AddScoped<ICurrentUserRightsProvider>(_ => new AllowAllCurrentUserRightsProvider());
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
