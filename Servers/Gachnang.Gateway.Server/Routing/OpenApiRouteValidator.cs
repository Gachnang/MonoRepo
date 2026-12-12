using Gachnang.Gateway.OpenApi;
using Microsoft.Extensions.Options;
using static Gachnang.Gateway.OpenApi.OpenApiService;

namespace Gachnang.Gateway.Routing;

/// <summary>
///     Validates that every path a destination documents is routed by a pattern the configuration names for its
///     cluster, and warns with the pattern to add where it is not. Routes come from the configuration, see
///     <see cref="RouteTable" />: a document is read for nothing but this warning, once per destination, and the service
///     stops when every destination has answered.
/// </summary>
internal sealed class OpenApiRouteValidator : BackgroundService
{
    /// <summary>The wait before the first retry of a destination that has not answered yet.</summary>
    private static readonly TimeSpan FirstRetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     The longest wait between two reads of a destination that never answers: one that is down for good costs twelve
    ///     requests an hour, one that arrives late is still caught.
    /// </summary>
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromMinutes(5);

    private readonly ILogger<OpenApiRouteValidator> _logger;
    private readonly OpenApiService _openApiService;

    private readonly IOptions<ReverseProxyDocumentConfig> _proxyConfig;

    public OpenApiRouteValidator(
        IOptions<ReverseProxyDocumentConfig> proxyConfig,
        OpenApiService openApiService,
        ILogger<OpenApiRouteValidator> logger)
    {
        _proxyConfig = proxyConfig;
        _openApiService = openApiService;
        _logger = logger;
    }

    /// <inheritdoc />
#pragma warning disable MA0051 // the wait, retry and stop of a destination belongs together, splitting it hides the backoff
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Dictionary<string, IReadOnlyList<string>> patternsByCluster = _proxyConfig.Value.Clusters.ToDictionary(
            cluster => cluster.Key,
            cluster => RouteTable.GetPatterns(cluster.Value),
            StringComparer.Ordinal);

        List<Entry> pending = GetPendingDestinations();

        while (pending.Count > 0)
        {
            if (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            foreach (Entry entry in pending.Where(static entry => entry.Due <= DateTime.UtcNow).ToList())
            {
                try
                {
                    DestinationPaths paths = await _openApiService.GetDestinationPathsAsync(
                        entry.Cluster,
                        entry.Destination,
                        stoppingToken);

                    if (paths.Unreadable)
                    {
                        entry.WaitLonger();
                        continue;
                    }

                    pending.Remove(entry);
                    Validate(entry, paths.Paths, patternsByCluster);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // the gateway fronts every service and must not die over the document of one of them: a
                    // destination that fails is waited on like one that answers nothing
                    entry.WaitLonger();
                    _logger.LogDebug(
                        ex,
                        "Reading the documents of destination '{Destination}' of cluster '{Cluster}' failed, read again in {Wait:c}.",
                        entry.Destination,
                        entry.Cluster,
                        entry.Wait);
                }
            }

            if (pending.Count == 0)
            {
                return;
            }

            TimeSpan wait = pending.Min(static entry => entry.Due - DateTime.UtcNow);
            try
            {
                await Task.Delay(wait > TimeSpan.Zero ? wait : TimeSpan.FromMilliseconds(100), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

#pragma warning restore MA0051

    /// <summary>
    ///     Every destination with an <c>OpenApi</c> url to read: a destination without one documents nothing to validate
    ///     against.
    /// </summary>
    private List<Entry> GetPendingDestinations()
    {
        List<Entry> pending = [];

        foreach ((string clusterKey, ReverseProxyDocumentConfig.Cluster cluster) in _proxyConfig.Value.Clusters)
        {
            foreach ((string destinationKey, ReverseProxyDocumentConfig.Cluster.Destination destination) in cluster
                         .Destinations)
            {
                if (string.IsNullOrEmpty(destination.OpenApi))
                {
                    _logger.LogInformation(
                        "Destination '{Destination}' of cluster '{Cluster}' names no OpenApi url and stays unvalidated.",
                        destinationKey,
                        clusterKey);
                    continue;
                }

                pending.Add(new(clusterKey, destinationKey));
            }
        }

        return pending;
    }

    private void Validate(
        Entry entry,
        IReadOnlyList<string> paths,
        Dictionary<string, IReadOnlyList<string>> patternsByCluster)
    {
        if (paths.Count == 0)
        {
            _logger.LogInformation(
                "Destination '{Destination}' of cluster '{Cluster}' lists no document this gateway routes with and stays unvalidated.",
                entry.Destination,
                entry.Cluster);
            return;
        }

        List<string> uncovered =
        [
            .. paths.Where(path =>
                !RouteTable.IsOwnPath(path) &&
                !RouteCoverage.IsCovered(patternsByCluster[entry.Cluster], path)),
        ];

        if (uncovered.Count == 0)
        {
            _logger.LogInformation(
                "All {PathCount} documented paths of destination '{Destination}' are routed by cluster '{Cluster}'.",
                paths.Count,
                entry.Destination,
                entry.Cluster);
            return;
        }

        // one line per pattern that would cover them, not per path: a module that gets no route at all documents dozens
        foreach (IGrouping<string, string> group in uncovered.GroupBy(
                     RouteCoverage.GetSuggestedPattern,
                     StringComparer.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "No route of cluster '{Cluster}' covers these documented paths of destination '{Destination}': {Paths}. Name '{Pattern}' in the Routes of the destination.",
                entry.Cluster,
                entry.Destination,
                string.Join(", ", group.Select(path => $"{path}{RoutedBy(entry.Cluster, path, patternsByCluster)}")),
                group.Key);
        }
    }

    /// <summary>
    ///     The cluster that answers the path today, when it is not the one that documents it - the path is not lost, it
    ///     is only on the wrong cluster.
    /// </summary>
    private static string RoutedBy(
        string clusterKey,
        string path,
        Dictionary<string, IReadOnlyList<string>> patternsByCluster)
    {
        string? other = patternsByCluster
            .Where(cluster => !cluster.Key.Equals(clusterKey, StringComparison.Ordinal) &&
                RouteCoverage.IsCovered(cluster.Value, path))
            .Select(static cluster => cluster.Key)
            .FirstOrDefault();

        return other is null ? string.Empty : $" routed by cluster '{other}'";
    }

    /// <summary>A destination still waiting for its first readable document, with the wait its failures earned it.</summary>
    private sealed class Entry
    {
        public Entry(string cluster, string destination)
        {
            Cluster = cluster;
            Destination = destination;
        }

        /// <summary>The cluster the destination belongs to.</summary>
        public string Cluster { get; }

        /// <summary>The key of the destination in the configuration.</summary>
        public string Destination { get; }

        /// <summary>The moment the destination is read again.</summary>
        public DateTime Due { get; private set; } = DateTime.UtcNow;

        /// <summary>The wait the last failure earned.</summary>
        public TimeSpan Wait { get; private set; }

        /// <summary>
        ///     Doubles the wait up to the cap and jitters it, so destinations that boot together do not answer every read in
        ///     the same moment.
        /// </summary>
        public void WaitLonger()
        {
            Wait = Wait == TimeSpan.Zero
                ? FirstRetryDelay
                : TimeSpan.FromSeconds(Math.Min(Wait.TotalSeconds * 2, MaxRetryDelay.TotalSeconds));

            Due = DateTime.UtcNow + Wait + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 500));
        }
    }
}
