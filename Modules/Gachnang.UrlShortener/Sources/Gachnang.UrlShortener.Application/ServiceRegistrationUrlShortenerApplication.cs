using Gachnang.Auth;
using Gachnang.Core;
using Gachnang.UrlShortener.ShortUrls;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.UrlShortener;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register
///     Gachnang.UrlShortener.Application.
/// </summary>
public static class ServiceRegistrationUrlShortenerApplication
{
    /// <summary>Adds the Gachnang.UrlShortener.Application services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangUrlShortenerApplication(this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangCoreApplication()
            .AddGachnangUrlShortenerApplicationContractPrivate()
            .AddGachnangAuthApiClientPublic()
            // services
            .AddSingleton<ShortUrlMeter>()
            // scoped services
            .AddScoped<IShortUrlServicePublic, ShortUrlService>()
            .AddScoped<IShortUrlServicePrivate, ShortUrlService>();
    }
}
