using Gachnang.Core;
using Gachnang.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.UrlShortener;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register
///     Gachnang.UrlShortener.ApplicationContract.Public.
/// </summary>
public static class ServiceRegistrationUrlShortenerApplicationContractPublic
{
    /// <summary>Adds the public Gachnang.UrlShortener services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangUrlShortenerApplicationContractPublic(
        this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangCoreApplicationContract()
            // JsonSerializerOptions for fast serialization
            .ConfigureJsonSerializerOptions([UrlShortenerJsonSerializerContextPublic.Default]);
    }
}
