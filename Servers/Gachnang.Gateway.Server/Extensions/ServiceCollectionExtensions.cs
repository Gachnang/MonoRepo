using Gachnang.Gateway.OpenApi;

namespace Gachnang.Gateway.Extensions;

internal static class ServiceCollectionExtensions
{
    public static IReverseProxyBuilder AddOpenApi(
        this IReverseProxyBuilder builder,
        IConfigurationSection configurationSection)
    {
        builder.Services.Configure<ReverseProxyDocumentConfig>(configurationSection);

        ReverseProxyDocumentConfig? config = configurationSection.Get<ReverseProxyDocumentConfig>();
        ConfigureHttpClient(builder, config);

        return builder;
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
                IHttpClientBuilder httpClientBuilder =
                    builder.Services.AddHttpClient($"{cluster.Key}_{destination.Key}");

                // Turn on resilience
                httpClientBuilder.AddStandardResilienceHandler();

                // Turn on service discovery
                httpClientBuilder.AddServiceDiscovery();
            }
        }
    }
}