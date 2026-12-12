using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Api;

namespace Gachnang.Gateway.OpenApi;

/// <summary>Defines the configuration for the reverse proxy documents.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Bound by Microsoft.Extensions.Configuration (Configure<ReverseProxyDocumentConfig> in ServiceCollectionExtensions and Program): the configuration binder writes the settable properties by reflection; the getters are consumed by the YARP route table, the health checks and the OpenAPI service.")]
internal sealed class ReverseProxyDocumentConfig
{
    /// <summary>
    ///     The clusters of the reverse proxy, with the route patterns of every destination: the routes of the proxy are
    ///     exactly what <c>Routes</c> names, see <see cref="Gachnang.Gateway.Routing.RouteTable" />.
    /// </summary>
    /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.IProxyConfig.Clusters" />
    public IReadOnlyDictionary<string, Cluster> Clusters { get; set; }
        = new Dictionary<string, Cluster>(StringComparer.Ordinal);

    /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.ClusterConfig" />
    public sealed class Cluster
    {
        /// <inheritdoc cref="Yarp.ReverseProxy.Configuration.ClusterConfig.Destinations" />
        public IReadOnlyDictionary<string, Destination> Destinations { get; set; }
            = new Dictionary<string, Destination>(StringComparer.Ordinal);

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

            /// <summary>
            ///     The route patterns of this destination, <c>;</c>-separated.
            ///     <para>
            ///         These are the routes of the cluster: what no pattern here covers is not routed, whatever a document of the
            ///         destination documents. The documents are read once to warn about a path no pattern covers, see
            ///         <see cref="Gachnang.Gateway.Routing.OpenApiRouteValidator" />.
            ///     </para>
            ///     <para>
            ///         A pattern is used exactly as written, the audience inside it included. A pattern on a path the gateway
            ///         answers itself, and a pattern YARP would reject, are skipped with a log line.
            ///     </para>
            /// </summary>
            public string? Routes { get; set; }
        }
    }
}
