using Gachnang.Core.Extensions;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.Domain.</summary>
public static class ServiceRegistrationCoreDomain
{
    /// <summary>Adds the Gachnang.Core.Domain services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCoreDomain(this IServiceCollection serviceCollection)
    {
        // Prevent duplicate registration
        if (serviceCollection.TryGetWeakReferenceValue(nameof(AddGachnangCoreDomain), out bool alreadyAdded) &&
            alreadyAdded)
        {
            return serviceCollection;
        }

        serviceCollection.SetWeakReferenceValue(nameof(AddGachnangCoreDomain), true);

        return serviceCollection
            // dependencies
            .AddGachnangCoreCommon()
            // Filters Common
            .AddSingleton<IDatabaseFilterForSoftDelete, DatabaseFilterForSoftDelete>()
            .AddContextSwitch<IDatabaseFilterForSoftDelete>(true)
            // Filters Identity
            .AddSingleton<IDatabaseFilterForOwnedByTenant, DatabaseFilterForOwnedByTenant>()
            .AddContextSwitch<IDatabaseFilterForOwnedByTenant>(true)
            .AddSingleton<IDatabaseFilterForOwnedByUser, DatabaseFilterForOwnedByUser>()
            .AddContextSwitch<IDatabaseFilterForOwnedByUser>(true)
            // Triggers Common
            .AddSingleton<IDatabaseTriggerForHasConcurrencyToken, DatabaseTriggerForHasConcurrencyToken>()
            .AddContextSwitch<IDatabaseTriggerForHasConcurrencyToken>(true)
            .AddSingleton<IDatabaseTriggerForHasCreationTime, DatabaseTriggerForHasCreationTime>()
            .AddContextSwitch<IDatabaseTriggerForHasCreationTime>(true)
            .AddSingleton<IDatabaseTriggerForHasLastModificationTime, DatabaseTriggerForHasLastModificationTime>()
            .AddContextSwitch<IDatabaseTriggerForHasLastModificationTime>(true)
            .AddSingleton<IDatabaseTriggerForSoftDelete, DatabaseTriggerForSoftDelete>()
            .AddContextSwitch<IDatabaseTriggerForSoftDelete>(true)
            .AddSingleton<IDatabaseTriggerForHasHistory, DatabaseTriggerForHasHistory>()
            .AddContextSwitch<IDatabaseTriggerForHasHistory>(true)
            // Triggers Identity
            .AddSingleton<IDatabaseTriggerForHasCreator, DatabaseTriggerForHasCreator>()
            .AddContextSwitch<IDatabaseTriggerForHasCreator>(true)
            .AddSingleton<IDatabaseTriggerForHasDeleter, DatabaseTriggerForHasDeleter>()
            .AddContextSwitch<IDatabaseTriggerForHasDeleter>(true)
            .AddSingleton<IDatabaseTriggerForHasLastModifier, DatabaseTriggerForHasLastModifier>()
            .AddContextSwitch<IDatabaseTriggerForHasLastModifier>(true)
            .AddSingleton<IDatabaseTriggerForOwnedByTenant, DatabaseTriggerForOwnedByTenant>()
            .AddContextSwitch<IDatabaseTriggerForOwnedByTenant>(true)
            .AddSingleton<IDatabaseTriggerForOwnedByUser, DatabaseTriggerForOwnedByUser>()
            .AddContextSwitch<IDatabaseTriggerForOwnedByUser>(true)
            // bundled filters and triggers
            .AddSingleton<IDatabaseFilters, DatabaseFilters>()
            .AddSingleton<IDatabaseTriggers, DatabaseTriggers>();
    }
}
