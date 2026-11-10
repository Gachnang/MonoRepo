using Microsoft.Extensions.DependencyInjection;
using Gachnang.Core;
using Gachnang.Core.Api;
using Gachnang.Core.Extensions;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register private
///     Gachnang.UrlShortener.ApiClient.
/// </summary>
public static class ServiceRegistrationUrlShortenerApiClientPrivate
{
    /// <summary>Adds the private Gachnang.UrlShortener services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangUrlShortenerApiClientPrivate(this IServiceCollection serviceCollection)
    {
        // TODO: Define how to save and retrieve the BaseAddress of modules (ServiceDiscovery?)

        return serviceCollection
            // dependencies
            .AddGachnangCoreApiClient(ApiAudience.Private)
            // Own
            .ConfigureJsonSerializerOptions(
                [UrlShortenerJsonSerializerContextPrivate.Default],
                [new ShortUrlId.ShortUrlIdSystemTextJsonConverter()])
            // clients
            .AddGachnangCoreRefitClient<IShortUrlServicePrivate>(new Uri("https://localhost:8000"))
            .Services;
    }
}