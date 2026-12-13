using FluentValidation;
using Gachnang.Core.Extensions;
using Gachnang.UrlShortener.ShortUrls;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.UrlShortener;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register
///     Gachnang.UrlShortener.ApplicationContract.Private.
/// </summary>
public static class ServiceRegistrationUrlShortenerApplicationContractPrivate
{
    /// <summary>Adds the private Gachnang.UrlShortener services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangUrlShortenerApplicationContractPrivate(
        this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangUrlShortenerApplicationContractPublic()
            // JsonSerializerOptions for fast serialization
            .ConfigureJsonSerializerOptions([UrlShortenerJsonSerializerContextPrivate.Default])
            // validators
            .AddSingleton<IValidator<ShortUrlCreateDto>, ShortUrlValidator>();
    }
}
