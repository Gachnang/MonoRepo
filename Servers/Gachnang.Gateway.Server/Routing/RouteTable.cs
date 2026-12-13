using Gachnang.Gateway.OpenApi;
using Microsoft.AspNetCore.Routing.Patterns;
using Yarp.ReverseProxy.Configuration;

namespace Gachnang.Gateway.Routing;

/// <summary>
///     Provides the routes of the reverse proxy from the <c>Routes</c> the configuration names for its destinations
///     and from nothing else: what no configured pattern covers is not routed.
/// </summary>
internal static class RouteTable
{
    /// <summary>
    ///     The paths the gateway answers itself. A route onto one of them matches the same request as the endpoint of the
    ///     gateway, and an ambiguous match fails every request to it - the health probe of the gateway included.
    /// </summary>
    private static readonly string[] OwnPaths = ["/health", "/alive", "/swagger", "/openapi"];

    /// <summary>
    ///     Builds the route of every configured pattern of every cluster. The first cluster that claims a pattern keeps
    ///     it; a pattern YARP would reject is skipped on its own, because a rejected pattern invalidates the whole
    ///     configuration handed with it and would take every other route down.
    /// </summary>
    public static List<RouteConfig> Build(ReverseProxyDocumentConfig config, ILogger logger)
    {
        List<RouteConfig> routes = [];
        Dictionary<string, string> owners = new(StringComparer.OrdinalIgnoreCase);

        foreach (string clusterKey in config.Clusters.Keys.OrderBy(static key => key, StringComparer.Ordinal))
        {
            foreach (string pattern in GetPatterns(config.Clusters[clusterKey]))
            {
                if (!IsRoutable(pattern))
                {
                    logger.LogWarning(
                        "Pattern '{Pattern}' of cluster '{Cluster}' is no valid route template and got skipped, every other route keeps working.",
                        pattern,
                        clusterKey);
                    continue;
                }

                if (IsOwnPath(pattern))
                {
                    logger.LogError(
                        "Pattern '{Pattern}' of cluster '{Cluster}' is a path the gateway answers itself and got skipped: routing it would fail every request to that path with an ambiguous match.",
                        pattern,
                        clusterKey);
                    continue;
                }

                if (owners.TryGetValue(pattern, out string? owner))
                {
                    logger.LogWarning(
                        "Path '{Path}' of cluster '{Cluster}' is already served by cluster '{Owner}' and got skipped.",
                        pattern,
                        clusterKey,
                        owner);
                    continue;
                }

                owners[pattern] = clusterKey;
                routes.Add(
                    new()
                    {
                        RouteId = $"{clusterKey}{pattern}",
                        ClusterId = clusterKey,
                        Match = new() { Path = pattern },
                    });
            }
        }

        logger.LogInformation(
            "Reverse proxy routes applied from the configuration: {RouteCount} - {Paths}",
            routes.Count,
            string.Join(", ", routes.Select(route => route.Match.Path)));

        return routes;
    }

    /// <summary>
    ///     The <c>;</c>-separated patterns every destination of a cluster names, used exactly as written, the audience
    ///     inside them included.
    /// </summary>
    public static IReadOnlyList<string> GetPatterns(ReverseProxyDocumentConfig.Cluster cluster)
    {
        return
        [
            .. cluster
                .Destinations.Values
                .SelectMany(destination =>
                    destination.Routes?.Split(';', StringSplitOptions.RemoveEmptyEntries) ??
                    Array.Empty<string>())
                .Select(pattern => pattern.Trim())
                .Where(static pattern => pattern.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary><see langword="true" /> for a path the gateway serves itself, on its own endpoints rather than forwarded.</summary>
    public static bool IsOwnPath(string path)
    {
        return OwnPaths.Any(own =>
            path.Equals(own, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith($"{own}/", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary><see langword="true" /> when YARP accepts the pattern as a route template.</summary>
    private static bool IsRoutable(string pattern)
    {
        try
        {
            RoutePatternFactory.Parse(pattern);
            return true;
        }
        catch (Exception ex) when (ex is RoutePatternException or ArgumentException)
        {
            return false;
        }
    }
}
