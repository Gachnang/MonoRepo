using Gachnang.Core.Common;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.Common.</summary>
public static class ServiceRegistrationCoreCommon
{
    /// <summary>Adds the Gachnang.Core.Common services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCoreCommon(this IServiceCollection serviceCollection)
    {
        // Prevent duplicate registration
        if (serviceCollection.TryGetWeakReferenceValue(nameof(AddGachnangCoreCommon), out bool alreadyAdded) &&
            alreadyAdded)
        {
            return serviceCollection;
        }

        serviceCollection.SetWeakReferenceValue(nameof(AddGachnangCoreCommon), true);

        return serviceCollection
            .AddSingleton(_ => TimeProvider.System)
            .AddSingleton<IGuidGenerator, GuidGenerator>()
            .AddSingleton<IStringLocalizerFactory, NullStringLocalizerFactory>()
            .AddSingleton<IStringLocalizer, NullStringLocalizer>()
            .AddSingleton(typeof(IStringLocalizer<>), typeof(NullStringLocalizer<>))
            .AddContextValue<AuthenticationStateValue?>()
            .AddScoped<IAuthenticationState, AuthenticationState>()
            .AddSingleton<IActivityState, ActivityState>()
            .AddSingleton<ILookupNormalizer, UpperInvariantLookupNormalizer>();
    }
}
