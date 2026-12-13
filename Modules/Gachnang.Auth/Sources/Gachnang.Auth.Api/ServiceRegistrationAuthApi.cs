using Gachnang.Auth.Connect;
using Gachnang.Core;
using Gachnang.Core.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Auth.Api.</summary>
public static class ServiceRegistrationAuthApi
{
    /// <summary>Adds the Gachnang.Auth services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthApi(this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangCoreApi()
            .AddRefitEndpoints()
            .AddGachnangAuthApplicationContractPrivate()
            .AddGachnangAuthApplication(true);
    }

    /// <summary>Configures the application to use Gachnang.Auth.Api.</summary>
    /// <param name="app">
    ///     The application builder is used to configure middleware components in the request processing
    ///     pipeline.
    /// </param>
    public static IApplicationBuilder UseGachnangAuthApi(this IApplicationBuilder app)
    {
        return app
            // dependencies
            .UseGachnangCoreApi()
            .UseGachnangAuthApplication()
            // endpoints
            .UseEndpoints(MapGachnangAuthApi);
    }

    /// <summary>Maps the endpoints for the Auth module on the provided route builder.</summary>
    /// <param name="routeBuilder">Used to configure the routing for the API endpoints.</param>
    public static void MapGachnangAuthApi(this IEndpointRouteBuilder routeBuilder)
    {
        routeBuilder.MapRefitEndpoints();
        routeBuilder.MapConnectEndpoints();
    }
}
