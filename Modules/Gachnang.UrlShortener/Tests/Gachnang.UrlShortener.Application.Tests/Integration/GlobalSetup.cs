using Gachnang.Core;
using Gachnang.Core.Persistence.Extensions;
using Gachnang.UrlShortener.Contexts;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.UrlShortener.Integration;

/// <summary>Global setup for the Gachnang.UrlShortener.Application integration tests.</summary>
public static class GlobalSetup
{
    /// <summary>Builds a service provider configured for integration testing of the UrlShortener application layer.</summary>
    /// <param name="connectionString">The connection string to the database under test.</param>
    /// <param name="serviceCollectionConfigure">Optional DI customization.</param>
    /// <param name="configurationConfigure">Optional configuration customization.</param>
    internal static async Task<ServiceProvider> GetServiceProviderAsync(
        string connectionString,
        Action<IServiceCollection>? serviceCollectionConfigure = null,
        Action<Dictionary<string, string?>>? configurationConfigure = null)
    {
        ServiceProvider serviceProvider = AbstractGlobalSetup.CreateServiceProvider(
            connectionString,
            dictionary =>
            {
                dictionary["ConnectionStrings:UrlShortenerDbContext"] = connectionString;
                configurationConfigure?.Invoke(dictionary);
            },
            sc =>
            {
                sc.AddLogging();
                sc.AddGachnangUrlShortenerPersistence();
                sc.AddGachnangUrlShortenerApplication();
                sc.AddDbContextForTesting<UrlShortenerDbContext>();

                serviceCollectionConfigure?.Invoke(sc);
            });

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        UrlShortenerDbContext context = scope.ServiceProvider.GetRequiredService<UrlShortenerDbContext>();
        await context.Database.EnsureCreatedAsync();

        return serviceProvider;
    }
}
