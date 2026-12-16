using System.Diagnostics.CodeAnalysis;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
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
    [SuppressMessage(
        "S1075",
        "S1075",
        Justification
            = "Development fallback BaseAddress: https://localhost:8000 is the gateway address used until the ServiceDiscovery decision (see the TODO above); the UrlShortener client registrations use the same literal.")]
    public static IServiceCollection AddGachnangAuthApiClientPublic(this IServiceCollection serviceCollection)
    {
        // TODO: Define how to save and retrieve the BaseAddress of modules (ServiceDiscovery?)
        Uri baseAddress = new("https://localhost:8000");

        return serviceCollection
            // dependencies
            .AddGachnangCoreApiClient(ApiAudience.Public)
            .AddGachnangAuthApplicationContractPublic()
            // clients
            .AddGachnangCoreRefitClient<IAuthRightServicePublic>(baseAddress)
            .Services.AddGachnangCoreRefitClient<IAuthRoleServicePublic>(baseAddress)
            .Services.AddGachnangCoreRefitClient<IAuthUserServicePublic>(baseAddress)
            .Services.AddGachnangCoreRefitClient<IAuthTenantService>(baseAddress)
            .Services
            // provider
            .AddScoped<ICurrentUserRightsProvider, CurrentUserRightsProvider>();
    }
}
