using Gachnang.Auth.Identity;
using Gachnang.Core;
using Gachnang.Core.Api;
using Gachnang.Core.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Auth.ApiClient.</summary>
public static class ServiceRegistrationAuthApiClientPublic
{
    /// <summary>Adds the Gachnang.Auth services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthApiClientPublic(this IServiceCollection serviceCollection)
    {
        // TODO: Define how to save and retrieve the BaseAddress of modules (ServiceDiscovery?)

        // clientFactory
        serviceCollection.AddHttpClient(
            nameof(Auth),
            static options => options.BaseAddress = new("https://localhost:8000"));

        return serviceCollection
            // dependencies
            .AddGachnangCoreApiClient(ApiAudience.Public)
            .AddGachnangAuthApplicationContractPublic()
            // clients
            .AddScoped<IAuthorisation, Authorisation>();
    }
}
