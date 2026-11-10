using Gachnang.Core.Api;
using Yarp.ReverseProxy.Configuration;

namespace Gachnang.Gateway.OpenApi;

/// <summary>Defines the configuration for the reverse proxy documents.</summary>
internal sealed class ReverseProxyDocumentConfig
{
    /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.IProxyConfig.Routes" />
    public IReadOnlyDictionary<string, RouteConfig> Routes { get; set; } =
        new Dictionary<string, RouteConfig>(StringComparer.Ordinal);

    /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.IProxyConfig.Clusters" />
    public IReadOnlyDictionary<string, Cluster> Clusters { get; set; } =
        new Dictionary<string, Cluster>(StringComparer.Ordinal);

    /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.ClusterConfig" />
    public sealed class Cluster
    {
        /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.ClusterConfig.Destinations" />
        public IReadOnlyDictionary<string, Destination> Destinations { get; set; } =
            new Dictionary<string, Destination>(StringComparer.Ordinal);

        /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.DestinationConfig" />
        public sealed class Destination
        {
            /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.DestinationConfig.Address" />
            public string Address { get; set; } = string.Empty;

            /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.DestinationConfig.Health" />
            public string? Health { get; set; }

            /// <summary>The endpoint to get collection of OpenAPI-Documents.</summary>
            public string? OpenApi { get; set; }

            /// <summary>The audience of this route.
            ///     <para>Must be the name of a value of <see cref="ApiAudience" />.</para>
            /// </summary>
            public string? Audience { get; set; }
        }
    }
}