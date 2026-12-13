using System.Text.Json;
using Gachnang.Core;
using Gachnang.Core.Api;
using Gachnang.UrlShortener.ShortUrls;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.UrlShortener;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.UrlShortener.Api.</summary>
public static class ServiceRegistrationUrlShortenerApi
{
    /// <summary>Adds the Gachnang.UrlShortener services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangUrlShortenerApi(this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangCoreApi()
            .AddRefitEndpoints()
            // dependency Gachnang.UrlShortener.Application.Contract.Private JsonSerializerContext
            .Configure<JsonSerializerOptions>(options =>
                options.TypeInfoResolverChain.Add(UrlShortenerJsonSerializerContextPrivate.Default))
            .Configure<JsonOptions>(options =>
                options.SerializerOptions.TypeInfoResolverChain.Add(UrlShortenerJsonSerializerContextPrivate.Default));
    }

    /// <summary>Configures the application to use Gachnang.UrlShortener.Api.</summary>
    /// <param name="app">
    ///     The application builder is used to configure middleware components in the request processing
    ///     pipeline.
    /// </param>
    public static IApplicationBuilder UseGachnangUrlShortenerApi(this IApplicationBuilder app)
    {
        return app
            // dependencies
            .UseGachnangCoreApi()
            // endpoints
            .UseEndpoints(MapGachnangUrlShortenerApi);
    }

    /// <summary>Maps the endpoints for the UrlShortener module on the provided route builder.</summary>
    /// <param name="routeBuilder">Used to configure the routing for the API endpoints.</param>
    public static void MapGachnangUrlShortenerApi(this IEndpointRouteBuilder routeBuilder)
    {
        // Redirect is mapped manually
        ShortUrlEndpoints.MapShortUrlRedirect(routeBuilder);

        routeBuilder.MapRefitEndpoints();
    }
}
