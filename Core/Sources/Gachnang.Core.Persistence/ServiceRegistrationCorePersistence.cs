using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.Persistence.</summary>
public static class ServiceRegistrationCorePersistence
{
    /// <summary>Adds the Gachnang.Core.Persistence services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCorePersistence(this IServiceCollection serviceCollection)
    {
        // Prevent duplicate registration
        if (serviceCollection.TryGetWeakReferenceValue(nameof(AddGachnangCorePersistence), out bool alreadyAdded) &&
            alreadyAdded)
        {
            return serviceCollection;
        }

        serviceCollection.SetWeakReferenceValue(nameof(AddGachnangCorePersistence), true);

        IConfiguration configuration = serviceCollection.GetConfiguration();
        return serviceCollection
            // dependencies
            .AddGachnangCoreDomain()
            // options
            .Configure<DbContextMigrationOption>(configuration.GetSection(nameof(DbContextMigrationOption)));
    }
}
