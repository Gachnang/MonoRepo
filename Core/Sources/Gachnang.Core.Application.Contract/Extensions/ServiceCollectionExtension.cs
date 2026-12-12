using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="IServiceCollection" />.</summary>
public static class ServiceCollectionExtension
{
    /// <summary>
    ///     Configures JSON serializer options for a service collection, allowing customization of type info resolvers and
    ///     converters.
    /// </summary>
    /// <param name="serviceCollection">
    ///     The service collection to register and configure the
    ///     <see cref="JsonSerializerOptions" /> to.
    /// </param>
    /// <param name="jsonTypeInfoResolvers">
    ///     Provides a collection of resolvers to customize how types are handled during
    ///     serialization.
    /// </param>
    /// <param name="jsonConverters">
    ///     Offers a set of converters to modify the serialization and deserialization process for
    ///     specific types.
    /// </param>
    public static IServiceCollection ConfigureJsonSerializerOptions(
        this IServiceCollection serviceCollection,
        IEnumerable<IJsonTypeInfoResolver>? jsonTypeInfoResolvers = null,
        IEnumerable<JsonConverter>? jsonConverters = null)
    {
        // getOrAdd JsonOptions
        JsonSerializerOptions jsonSerializerOptions;
        if (serviceCollection.TryGetJsonSerializerOptions(out ServiceDescriptor? serviceDescriptor) &&
            (serviceDescriptor.IsKeyedService
                ? serviceDescriptor.KeyedImplementationInstance
                : serviceDescriptor.ImplementationInstance) is JsonSerializerOptions fromServiceCollection)
        {
            jsonSerializerOptions = fromServiceCollection;
        }
        else
        {
            jsonSerializerOptions = new(JsonSerializerOptions.Web);
            serviceCollection.AddSingleton(jsonSerializerOptions);
        }

        // configure JsonSerializerOptions
        if (jsonTypeInfoResolvers != null)
        {
            foreach (IJsonTypeInfoResolver jsonTypeInfoResolver in jsonTypeInfoResolvers)
            {
                jsonSerializerOptions.TypeInfoResolverChain.Add(jsonTypeInfoResolver);
            }
        }

        if (jsonConverters != null)
        {
            foreach (JsonConverter jsonConverter in jsonConverters)
            {
                jsonSerializerOptions.Converters.Add(jsonConverter);
            }
        }

        return serviceCollection;
    }

    private static bool TryGetJsonSerializerOptions(
        this IServiceCollection serviceCollection,
        [NotNullWhen(true)] out ServiceDescriptor? serviceDescriptor)
    {
        Type serviceType = typeof(JsonSerializerOptions);
        for (int i = serviceCollection.Count - 1; i >= 0; i--)
        {
            if (serviceCollection[i].ServiceType != serviceType)
            {
                continue;
            }

            serviceDescriptor = serviceCollection[i];
            return true;
        }

        serviceDescriptor = null;
        return false;
    }
}
