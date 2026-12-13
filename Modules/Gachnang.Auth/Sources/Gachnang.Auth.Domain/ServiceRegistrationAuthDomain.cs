using Gachnang.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Auth.Domain.</summary>
public static class ServiceRegistrationAuthDomain
{
    /// <summary>Adds the Gachnang.Auth.Domain services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthDomain(this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangCoreDomain();
    }
}
