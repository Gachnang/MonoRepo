using System.Text.Json;
using Gachnang.Core.Caching;
using Gachnang.Core.Extensions;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.Application.</summary>
public static class ServiceRegistrationCoreApplication
{
    /// <summary>Adds the Gachnang.Core.Application services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCoreApplication(this IServiceCollection serviceCollection)
    {
        // Prevent duplicate registration
        if (serviceCollection.TryGetWeakReferenceValue(nameof(AddGachnangCoreApplication), out bool alreadyAdded) &&
            alreadyAdded)
        {
            return serviceCollection;
        }

        serviceCollection.SetWeakReferenceValue(nameof(AddGachnangCoreApplication), true);

        // HybridCache
        serviceCollection.AddHybridCache(options =>
        {
            // Maximum size of a cache entry. Default value is 1 MB. Attempts to store values over this size are logged, and the value isn't stored in cache.
            options.MaximumPayloadBytes = 1024 * 1024;
            //  Maximum length of a cache key. Default value is 1024 characters. Attempts to store values over this size are logged, and the value isn't stored in cache.
            options.MaximumKeyLength = 1024;

            options.DefaultEntryOptions = new()
            {
                Expiration = TimeSpan.FromSeconds(300), LocalCacheExpiration = TimeSpan.FromSeconds(120),
            };
        });
        // HybridCache serializer uses DefaultJsonSerializerFactory by default, which uses System.Text.Json with options registered keyed by IHybridCacheSerializer<>.
        // We redirect the keyed registration to the default JsonSerializerOptions registered in the service collection
        serviceCollection
            .AddKeyedTransient<JsonSerializerOptions>(
                typeof(IHybridCacheSerializer<>),
                (sp, _) => sp.GetRequiredService<JsonSerializerOptions>())

            // dependencies
            .AddGachnangCoreCommon()

            // services: the transactional cache buffers writes while the unit of work is open and applies them on save.
            .AddScoped<HybridCacheProxy>()
            .AddScoped<TransactionalCache>(static sp => new(sp.GetRequiredService<HybridCacheProxy>()))
            .AddScoped<ICache>(static sp => sp.GetRequiredService<TransactionalCache>())
            .AddScoped<ICacheTransaction>(static sp => sp.GetRequiredService<TransactionalCache>());

        return serviceCollection;
    }
}
