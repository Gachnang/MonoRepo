using Gachnang.Core.Api;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Options;
using Gachnang.Gateway.OpenApi;
using Yarp.ReverseProxy.Configuration;

namespace Gachnang.Gateway.Routing;

/// <summary>Reads the routes of the reverse proxy from the OpenAPI documents of the destinations and updates the
///     proxy configuration. A module adds an endpoint without the AppHost having to know a single path.
///     <para>Every documented path becomes a route. The one module prefix the paths of a cluster share gets a
///     catch-all route on top, so an endpoint that is not documented is reachable under the prefix of its module too.
///     The concrete route wins over the catch-all, the catch-all of the cluster that claimed the prefix first wins
///     over another cluster.</para>
///     <para>A prefix is claimed automatically for an api path of at least <c>api</c> and the name of a module only.
///     A path that names no module, and a cluster whose paths name more than one, get no catch-all: that prefix
///     belongs to nobody or to two, so it has to be named by hand in the <c>Routes</c> of the destination, and the
///     log names the paths waiting for it.</para>
///     <para>A destination gets two additions: the patterns of its <c>Routes</c> configuration, for a path no document
///     names, and none of the paths the gateway answers itself, which would collide with its own endpoints.</para></summary>
internal sealed class OpenApiRouteRefreshService : BackgroundService
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(10);

    /// <summary>The segments an api path needs to name a module: the api base route and the name of the module.</summary>
    private const int ModuleSegments = 2;

    /// <summary>The segments of the prefix an endpoint shares with the endpoints of its module:
    ///     <c>/api/{audience}/{version}/{module}</c>.</summary>
    private const int ModulePrefixSegments = 4;

    /// <summary>The paths the gateway answers itself. A module that documents one of them must not get a route onto
    ///     its cluster: the request would then match the endpoint of the gateway and the proxy route at once, and an
    ///     ambiguous match fails - the health probe of the gateway included.</summary>
    private static readonly string[] OwnPaths = ["/health", "/alive", "/swagger", "/openapi"];

    private readonly InMemoryConfigProvider _configProvider;
    private readonly IOptions<ReverseProxyDocumentConfig> _proxyConfig;
    private readonly OpenApiService _openApiService;
    private readonly ILogger<OpenApiRouteRefreshService> _logger;
    private readonly Dictionary<string, IReadOnlyList<string>> _pathsByCluster = new(StringComparer.Ordinal);

    public OpenApiRouteRefreshService(
        InMemoryConfigProvider configProvider,
        IOptions<ReverseProxyDocumentConfig> proxyConfig,
        OpenApiService openApiService,
        ILogger<OpenApiRouteRefreshService> logger)
    {
        _configProvider = configProvider;
        _proxyConfig = proxyConfig;
        _openApiService = openApiService;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshRoutesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh the routes of the reverse proxy.");
            }

            // waited after a failure as well: retrying without the interval hammers the upstreams
            try
            {
                await Task.Delay(RefreshInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task RefreshRoutesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<string, IReadOnlyList<string>> paths =
            await _openApiService.GetOperationPathsAsync(cancellationToken);

        bool changed = false;
        foreach ((string clusterKey, IReadOnlyList<string> patterns) in paths)
        {
            if (patterns.Count == 0)
            {
                // shortcut: a cluster without documented paths is either still starting or unreachable, keep the
                // routes of the last readable document instead of taking a working route down
                continue;
            }

            if (_pathsByCluster.TryGetValue(clusterKey, out IReadOnlyList<string>? known) &&
                known.SequenceEqual(patterns, StringComparer.Ordinal))
            {
                continue;
            }

            _pathsByCluster[clusterKey] = patterns;
            changed = true;
        }

        if (!changed)
        {
            return;
        }

        _configProvider.Update(BuildRoutes(), _configProvider.GetConfig().Clusters);
    }

    private List<RouteConfig> BuildRoutes()
    {
        List<RouteConfig> routes = [];
        Dictionary<string, string> owners = new(StringComparer.OrdinalIgnoreCase);

        // the clusters of the configuration, not the ones with a readable document: a cluster whose upstream is still
        // booting has no entry in _pathsByCluster, and would never get the routes its configuration names
        foreach (string clusterKey in _proxyConfig.Value.Clusters.Keys.OrderBy(
                     static key => key,
                     StringComparer.Ordinal))
        {
            IReadOnlyList<string> patterns =
            [
                .. (_pathsByCluster.GetValueOrDefault(clusterKey) ?? Array.Empty<string>()).Where(static path =>
                    !IsOwnPath(path)),
            ];

            IReadOnlyList<string> catchAlls = GetCatchAlls(clusterKey, patterns);

            // an explicit pattern is complete as it is written, so it is routed but gets no catch-all of its own
            foreach (string pattern in patterns.Concat(GetExplicitRoutes(clusterKey)).Concat(catchAlls))
            {
                if (!IsRoutable(pattern))
                {
                    _logger.LogWarning(
                        "Pattern '{Pattern}' of cluster '{Cluster}' is no valid route template and got skipped, every other route keeps working.",
                        pattern,
                        clusterKey);
                    continue;
                }

                if (owners.TryGetValue(pattern, out string? owner))
                {
                    _logger.LogWarning(
                        "Path '{Path}' of cluster '{Cluster}' is already served by cluster '{Owner}' and got skipped.",
                        pattern,
                        clusterKey,
                        owner);
                    continue;
                }

                owners[pattern] = clusterKey;
                routes.Add(
                    new RouteConfig
                    {
                        RouteId = $"{clusterKey}{pattern}",
                        ClusterId = clusterKey,
                        Match = new RouteMatch { Path = pattern },
                    });
            }
        }

        _logger.LogInformation(
            "Reverse proxy routes refreshed to {RouteCount}: {Paths}",
            routes.Count,
            string.Join(", ", routes.Select(r => r.Match.Path)));

        return routes;
    }

    /// <summary>The patterns the configuration names for the destinations of a cluster, for a path no OpenAPI document
    ///     of that destination shows.</summary>
    private List<string> GetExplicitRoutes(string clusterKey) =>
    [
        .. _proxyConfig
            .Value.Clusters[clusterKey]
            .Destinations.Values
            .SelectMany(destination =>
                destination.Routes?.Split(';', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>())
            .Select(pattern => pattern.Trim())
            .Where(static pattern => pattern.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary><see langword="true" /> for a path the gateway serves itself, on its own endpoints rather than
    ///     forwarded.</summary>
    private static bool IsOwnPath(string path) =>
        OwnPaths.Any(own =>
            path.Equals(own, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith($"{own}/", StringComparison.OrdinalIgnoreCase));

    /// <summary>The catch-all of the one module the documented paths of a cluster belong to, empty when there is
    ///     nothing to claim: no path names a module, or they name more than one. Guessing a prefix broader than the
    ///     module would route requests of another module onto this cluster.</summary>
    private List<string> GetCatchAlls(string clusterKey, IReadOnlyList<string> patterns)
    {
        string[] withoutModule = [.. patterns.Where(static path => GetPrefix(path) == null)];
        if (withoutModule.Length > 0)
        {
            _logger.LogWarning(
                "Paths of cluster '{Cluster}' name no module and get their documented route only: {Paths}. A prefix they need belongs in the Routes of the destination.",
                clusterKey,
                string.Join(", ", withoutModule));
        }

        string?[] modules =
        [
            .. patterns
                .Select(GetPrefix)
                .Where(static prefix => prefix != null)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];

        if (modules.Length != 1)
        {
            if (modules.Length > 1)
            {
                _logger.LogWarning(
                    "Paths of cluster '{Cluster}' name more than one module: {Prefixes}. None of them gets a catch-all; name the prefixes in the Routes of the destination.",
                    clusterKey,
                    string.Join(", ", modules));
            }

            return [];
        }

        return [$"{modules[0]}/{{**catch-all}}"];
    }

    /// <summary><see langword="true" /> when YARP accepts the pattern as a route template. A pattern it rejects
    ///     invalidates the whole configuration handed with it, so without this check a single malformed path would
    ///     keep every other route from ever being updated.</summary>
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

    /// <summary>The path an endpoint of the same module shares: <c>/api/{audience}/{version}/{module}</c>. <see
    ///     langword="null" /> for a path that names no module - a first segment other than the api base route, or
    ///     fewer segments than it and a name - where every shorter prefix would claim more than the path.</summary>
    private static string? GetPrefix(string path)
    {
        string[] segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < ModuleSegments ||
            !string.Equals(segments[0], ApiConsts.ApiBaseRoutePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return $"/{string.Join('/', segments[..Math.Min(segments.Length, ModulePrefixSegments)])}";
    }
}
