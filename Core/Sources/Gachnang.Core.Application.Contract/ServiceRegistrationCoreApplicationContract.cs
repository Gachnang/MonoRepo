using Gachnang.Core.Extensions;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> to register
///     Gachnang.Core.Application.Contract.
/// </summary>
public static class ServiceRegistrationCoreApplicationContract
{
    /// <summary>Adds the Gachnang.Core.Application.Contract services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCoreApplicationContract(this IServiceCollection serviceCollection)
    {
        return serviceCollection.ConfigureJsonSerializerOptions(
            [
                CoreJsonSerializerContext.Default,
                CoreGenericJsonSerializerContext.Default,
            ],
            [
                new UserId.UserIdSystemTextJsonConverter(),
                new TenantId.TenantIdSystemTextJsonConverter(),
                new HistoryId.HistoryIdSystemTextJsonConverter(),
            ]);
    }
}
