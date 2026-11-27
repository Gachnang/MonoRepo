using Gachnang.Gateway.OpenApi;
using Gachnang.Gateway.Routing;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Configuration;

namespace Gachnang.Gateway.Extensions;

internal static class ServiceCollectionExtensions
{
    /// <summary>The time a single upstream request for a document list or an OpenAPI document may take.</summary>
    private static readonly TimeSpan OpenApiRequestTimeout = TimeSpan.FromSeconds(10);

    public static IReverseProxyBuilder AddOpenApi(
        this IReverseProxyBuilder builder,
        IConfigurationSection configurationSection)
    {
        builder.Services.Configure<ReverseProxyDocumentConfig>(configurationSection);

        ReverseProxyDocumentConfig? config = configurationSection.Get<ReverseProxyDocumentConfig>();
        ConfigureHttpClient(builder, config);

        return builder;
    }

    /// <summary>Adds the routes of the reverse proxy from the OpenAPI documents of the configured destinations
    ///     instead of the <c>ReverseProxy:Routes</c> configuration, which the proxy therefore never reads.</summary>
    public static IReverseProxyBuilder AddOpenApiRoutes(this IReverseProxyBuilder builder)
    {
        builder.Services.AddSingleton(sp => new InMemoryConfigProvider(
            [],
            GetClusters(sp.GetRequiredService<IOptions<ReverseProxyDocumentConfig>>().Value)));
        builder.Services.AddSingleton<IProxyConfigProvider>(sp => sp.GetRequiredService<InMemoryConfigProvider>());
        builder.Services.AddHostedService<OpenApiRouteRefreshService>();

        return builder;
    }

    /// <summary>The clusters as YARP sees them, built from <c>Address</c> and <c>Health</c> of every destination and
    ///     nothing else: a cluster setting the configuration holds besides those - a load balancing policy, an active
    ///     health probe - is ignored here, not failed on.</summary>
    private static List<ClusterConfig> GetClusters(ReverseProxyDocumentConfig config) =>
        config
            .Clusters.Select(cluster => new ClusterConfig
            {
                ClusterId = cluster.Key,
                Destinations = cluster.Value.Destinations.ToDictionary(
                    destination => destination.Key,
                    destination => new DestinationConfig
                    {
                        Address = destination.Value.Address, Health = destination.Value.Health,
                    },
                    StringComparer.Ordinal),
            })
            .ToList();

    private static void ConfigureHttpClient(IReverseProxyBuilder builder, ReverseProxyDocumentConfig? config)
    {
        if (config == null)
        {
            return;
        }

        foreach (KeyValuePair<string, ReverseProxyDocumentConfig.Cluster> cluster in config.Clusters)
        {
            foreach (KeyValuePair<string, ReverseProxyDocumentConfig.Cluster.Destination> destination in cluster.Value
                         .Destinations)
            {
                IHttpClientBuilder httpClientBuilder =
                    builder.Services.AddHttpClient($"{cluster.Key}_{destination.Key}");

                // Turn on resilience
                httpClientBuilder.AddStandardResilienceHandler();

                // Turn on service discovery
                httpClientBuilder.AddServiceDiscovery();

                // an unreachable upstream must not stall the document aggregation or the route refresh
                httpClientBuilder.ConfigureHttpClient(client => client.Timeout = OpenApiRequestTimeout);
            }
        }
    }
}