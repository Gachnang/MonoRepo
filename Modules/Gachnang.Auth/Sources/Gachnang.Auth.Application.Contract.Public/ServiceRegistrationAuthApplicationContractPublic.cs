using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register
///     Gachnang.Auth.ApplicationContract.
/// </summary>
public static class ServiceRegistrationAuthApplicationContractPublic
{
    /// <summary>Adds the Gachnang.Auth services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthApplicationContractPublic(this IServiceCollection serviceCollection)
    {
        return serviceCollection
            // dependencies
            .AddGachnangCoreApplicationContract()
            // JsonSerializerOptions for fast serialization
            .ConfigureJsonSerializerOptions(
                [AuthJsonSerializerContextPublic.Default],
                [
                    new AuthRightId.AuthRightIdSystemTextJsonConverter(),
                    new AuthRoleId.AuthRoleIdSystemTextJsonConverter(),
                ]);
        // validators
    }
}
