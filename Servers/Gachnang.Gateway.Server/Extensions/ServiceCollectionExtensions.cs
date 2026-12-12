using Gachnang.Gateway.OpenApi;
using Gachnang.Gateway.Routing;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Configuration;

namespace Gachnang.Gateway.Extensions;

internal static class ServiceCollectionExtensions
{
    /// <summary>The log category of the route table, which is built here rather than in a type of its own.</summary>
    private const string RouteLoggerCategory = "Gachnang.Gateway.Routing";

    /// <summary>The time a single upstream request for a document list or an OpenAPI document may take, retries included.</summary>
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

    /// <summary>
    ///     Adds the routes of the reverse proxy, built from the <c>Routes</c> the destinations name before the proxy ever
    ///     reads its configuration, so no request meets a gateway without routes. The OpenAPI documents of a destination are
    ///     read once, by <see cref="OpenApiRouteValidator" />, to warn about a path no route covers.
    /// </summary>
    public static IReverseProxyBuilder AddOpenApiRoutes(this IReverseProxyBuilder builder)
    {
        builder.Services.AddSingleton(sp =>
        {
            ReverseProxyDocumentConfig config = sp.GetRequiredService<IOptions<ReverseProxyDocumentConfig>>().Value;
            ILogger logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(RouteLoggerCategory);

            return new InMemoryConfigProvider(RouteTable.Build(config, logger), GetClusters(config));
        });

        builder.Services.AddSingleton<IProxyConfigProvider>(sp => sp.GetRequiredService<InMemoryConfigProvider>());
        builder.Services.AddHostedService<OpenApiRouteValidator>();

        return builder;
    }

    /// <summary>
    ///     The clusters as YARP sees them, built from <c>Address</c> and <c>Health</c> of every destination and nothing
    ///     else: a cluster setting the configuration holds besides those - a load balancing policy, an active health probe -
    ///     is ignored here, not failed on.
    /// </summary>
    private static List<ClusterConfig> GetClusters(ReverseProxyDocumentConfig config)
    {
        return config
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
    }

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
                IHttpClientBuilder httpClientBuilder
                    = builder.Services.AddHttpClient($"{cluster.Key}_{destination.Key}");

                // an unreachable upstream must not stall the document aggregation or the route validation
                httpClientBuilder
                    .AddServiceDiscovery()
                    .ConfigureHttpClient(client => client.Timeout = OpenApiRequestTimeout)
                    .AddStandardResilienceHandler();
            }
        }
    }
}
