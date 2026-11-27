using Gachnang.Core.Api;

namespace Gachnang.Gateway.OpenApi;

/// <summary>Defines the configuration for the reverse proxy documents.</summary>
internal sealed class ReverseProxyDocumentConfig
{
    /// <summary>The clusters of the reverse proxy. Routes are not configured here: they are the paths the
    ///     destinations document, see <see cref="Gachnang.Gateway.Routing.OpenApiRouteRefreshService" />.</summary>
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

            /// <summary>The route patterns this destination is routed with in addition to the paths read from its
            ///     OpenAPI documents, <c>;</c>-separated.
            ///     <para>For a path no document of the destination names, such as the discovery endpoint OpenIddict
            ///     serves itself. A pattern is used exactly as written, the audience inside it included.</para>
            /// </summary>
            public string? Routes { get; set; }
        }
    }
}