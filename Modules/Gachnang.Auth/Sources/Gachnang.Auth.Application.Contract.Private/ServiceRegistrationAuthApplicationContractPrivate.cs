using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register
///     Gachnang.Auth.ApplicationContract.
/// </summary>
public static class ServiceRegistrationAuthApplicationContractPrivate
{
    /// <summary>Adds the Gachnang.Auth services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthApplicationContractPrivate(
        this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangAuthApplicationContractPublic()
            // JsonSerializerOptions for fast serialization
            .ConfigureJsonSerializerOptions([AuthJsonSerializerContextPrivate.Default])
            // validators
            .AddSingleton<AuthRightCreateDtoValidator>()
            .AddSingleton<AuthRightUpdateDtoValidator>()
            .AddSingleton<AuthRoleCreateDtoValidator>()
            .AddSingleton<AuthRoleUpdateDtoValidator>()
            .AddSingleton<AuthRoleTranslationCreateDtoValidator>()
            .AddSingleton<AuthRoleTranslationUpdateDtoValidator>()
            .AddSingleton<AuthTenantCreateDtoValidator>()
            .AddSingleton<AuthTenantUpdateDtoValidator>()
            .AddSingleton<AuthUserCreateDtoValidator>()
            .AddSingleton<AuthUserUpdateDtoValidator>()
            .AddSingleton<ClaimDtoValidator>();
    }
}
