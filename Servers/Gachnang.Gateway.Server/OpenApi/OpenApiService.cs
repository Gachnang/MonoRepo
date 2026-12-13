using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Gachnang.Core.Api;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using static Gachnang.Gateway.OpenApi.ReverseProxyDocumentConfig.Cluster;

namespace Gachnang.Gateway.OpenApi;

internal sealed class OpenApiService : IDisposable
{
    /// <summary>
    ///     How long the list of a destination and the bytes of a document are reused, so opening the Swagger UI again
    ///     does not ask every upstream again. A stale entry costs a stale page and never a wrong route: the routes come from
    ///     the configuration.
    /// </summary>
    private static readonly TimeSpan DocumentLifetime = TimeSpan.FromMinutes(2);

    private readonly ActivitySource _activitySource = new(nameof(Gachnang));
    private readonly IOptions<ReverseProxyDocumentConfig> _config;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<OpenApiService> _logger;

    private readonly IMemoryCache _memoryCache;

    public OpenApiService(
        IMemoryCache memoryCache,
        IOptions<ReverseProxyDocumentConfig> config,
        IHttpClientFactory httpClientFactory,
        ILogger<OpenApiService> logger)
    {
        _memoryCache = memoryCache;
        _config = config;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _activitySource.Dispose();
        _memoryCache.Dispose();
    }

    public async Task<string> GetOpenApiDocumentJsonAsync(
        string documentName,
        Action<OpenApiDocument>? transformer = null,
        CancellationToken cancellationToken = default)
    {
        documentName = documentName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? documentName[..^5]
            : documentName;

        OpenApiDocument openApiDocument = await GetOpenApiDocumentAsync(documentName, cancellationToken);

        transformer?.Invoke(openApiDocument);

        await using MemoryStream ms = new();
        await using (StreamWriter sw = new(ms, Encoding.UTF8, leaveOpen: true))
        {
            OpenApiJsonWriter writer = new(sw);
            openApiDocument.SerializeAsV31(writer);
        }

        ms.Position = 0;
        return await new StreamReader(ms).ReadToEndAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyDictionary<string, OpenApiDestination>>>
        GetOpenApiDocumentsAsync(CancellationToken cancellationToken = default)
    {
        Dictionary<string, IReadOnlyDictionary<string, OpenApiDestination>> result = new(StringComparer.Ordinal);

        // foreach cluster
        foreach ((string clusterKey, ReverseProxyDocumentConfig.Cluster cluster) in _config.Value.Clusters)
        {
            Dictionary<string, OpenApiDestination> resultEntry = new(StringComparer.Ordinal);

            // foreach destination
            foreach ((string destinationKey, Destination destination) in cluster.Destinations.Where(d =>
                         !string.IsNullOrEmpty(d.Value.OpenApi)))
            {
                OpenApiDto[]? openApiDtos = await GetOpenApiListAsync(
                    clusterKey,
                    destinationKey,
                    destination,
                    cancellationToken);
                if (openApiDtos != null)
                {
                    resultEntry.Add(destinationKey, new(destination, openApiDtos));
                }
            }

            result.Add(clusterKey, resultEntry);
        }

        return result;
    }

    /// <summary>
    ///     The paths the documents of one destination document, for the route validation of
    ///     <see cref="Gachnang.Gateway.Routing.OpenApiRouteValidator" />.
    /// </summary>
    public async Task<DestinationPaths> GetDestinationPathsAsync(
        string clusterKey,
        string destinationKey,
        CancellationToken cancellationToken)
    {
        Destination? destination = _config
            .Value.Clusters.GetValueOrDefault(clusterKey)
            ?.Destinations.GetValueOrDefault(destinationKey);

        if (destination == null)
        {
            return new(false, []);
        }

        OpenApiDto[]? openApiDtos = await GetOpenApiListAsync(
            clusterKey,
            destinationKey,
            destination,
            cancellationToken);

        // no list is no answer: the validation has to ask again
        if (openApiDtos == null)
        {
            return new(true, []);
        }

        // the destination answers but lists nothing this gateway routes with: asking again changes nothing
        if (openApiDtos.Length == 0)
        {
            return new(false, []);
        }

        HttpClient httpClient = _httpClientFactory.CreateClient($"{clusterKey}_{destinationKey}");
        (bool readable, List<string> paths) = await ReadDocumentedPathsAsync(
            httpClient,
            destination,
            openApiDtos,
            cancellationToken);

        if (!readable)
        {
            return new(true, []);
        }

        return new(
            false,
            paths.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path, StringComparer.Ordinal).ToList());
    }

    /// <summary>The paths of every document of a destination that could be parsed, and whether any of them could.</summary>
    private async Task<(bool Readable, List<string> Paths)> ReadDocumentedPathsAsync(
        HttpClient httpClient,
        Destination destination,
        IReadOnlyList<OpenApiDto> openApiDtos,
        CancellationToken cancellationToken)
    {
        List<string> paths = [];
        bool readable = false;

        // foreach OpenApi-Document of the destination
        foreach (OpenApiDto openApi in openApiDtos)
        {
            Uri requestUri = new(new(destination.Address, UriKind.Absolute), new Uri(openApi.Url, UriKind.Relative));

            OpenApiDocument? document = await GetDocumentAsync(
                httpClient,
                requestUri,
                openApi.DocumentName,
                cancellationToken);

            if (document == null)
            {
                continue;
            }

            readable = true;
            paths.AddRange(document.Paths.Select(path => path.Key).Where(path => path.Length > 1));
        }

        return (readable, paths);
    }

    /// <summary>
    ///     The documents a destination advertises, filtered to the audiences of this gateway,
    ///     <see
    ///         langword="null" />
    ///     when its list could not be read. A list that failed is not cached, so a destination that is still booting keeps
    ///     being asked.
    /// </summary>
    private async Task<OpenApiDto[]?> GetOpenApiListAsync(
        string clusterKey,
        string destinationKey,
        Destination destination,
        CancellationToken cancellationToken)
    {
        string key = $"list:{clusterKey}_{destinationKey}";
        if (_memoryCache.TryGetValue(key, out OpenApiDto[]? cached))
        {
            return cached;
        }

        Uri requestUri = new(new(destination.Address, UriKind.Absolute), destination.OpenApi);
        try
        {
            OpenApiDto[]? openApiDtos
                = (await _httpClientFactory
                    .CreateClient($"{clusterKey}_{destinationKey}")
                    .GetFromJsonAsync<OpenApiDto[]>(requestUri, cancellationToken))
                // filter result: only get the ones matching the defined audiences
                ?.Where(openApi =>
                    destination.Audience?.Split(";").Contains(openApi.ApiAudience, StringComparer.OrdinalIgnoreCase) ==
                    true)
                .ToArray();

            if (openApiDtos != null)
            {
                _memoryCache.Set(key, openApiDtos, DocumentLifetime);
            }

            return openApiDtos;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to load OpenApiDto '{OpenApiDocumentPaths}'", requestUri.ToString());
            return null;
        }
    }

    /// <summary>
    ///     The document, <see langword="null" /> when its bytes cannot be read or do not parse. The bytes are what the
    ///     cache holds: a document is parsed per use, so no parsed document is ever shared between readers.
    /// </summary>
    private async Task<OpenApiDocument?> GetDocumentAsync(
        HttpClient httpClient,
        Uri requestUri,
        string documentName,
        CancellationToken cancellationToken)
    {
        string key = $"document:{requestUri}";
        byte[]? document = _memoryCache.TryGetValue(key, out byte[]? cached) ? cached : null;
        if (document == null)
        {
            try
            {
                document = await httpClient.GetByteArrayAsync(requestUri, cancellationToken);
                _memoryCache.Set(key, document, DocumentLifetime);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    ex,
                    "Failed to load OpenApiDocument {OpenApiDocumentName} at '{OpenApiDocumentPath}'",
                    documentName,
                    requestUri.ToString());

                return null;
            }
        }

        try
        {
            ReadResult readResult = await OpenApiDocument.LoadAsync(
                new MemoryStream(document),
                OpenApiConstants.Json,
                cancellationToken: cancellationToken);

            return readResult.Document;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(
                ex,
                "Failed to parse OpenApiDocument {OpenApiDocumentName} at '{OpenApiDocumentPath}'",
                documentName,
                requestUri.ToString());

            return null;
        }
    }

    public async Task<OpenApiDocument> GetOpenApiDocumentAsync(
        string documentName,
        CancellationToken cancellationToken = default)
    {
        // logging
        using Activity? activity = _activitySource.StartActivity(
            $"{nameof(GetOpenApiDocumentAsync)} for '{documentName}'");

        // get all OpenApi-DocumentPath with the requested documentName
        List<OpenApiDocument> readResults = new();
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, OpenApiDestination>> openApiDtos
            = await GetOpenApiDocumentsAsync(cancellationToken);
        foreach ((string clusterKey, IReadOnlyDictionary<string, OpenApiDestination> destinations) in openApiDtos)
        {
            foreach ((string destinationKey, OpenApiDestination openApiDestination) in destinations)
            {
                foreach (OpenApiDto openApi in openApiDestination.OpenApiDtos.Where(openApi =>
                             openApi.DocumentName.Equals(documentName, StringComparison.OrdinalIgnoreCase)))
                {
                    // request
                    HttpClient httpClient = _httpClientFactory.CreateClient($"{clusterKey}_{destinationKey}");
                    Uri requestUri = new(
                        new(openApiDestination.Destination.Address, UriKind.Absolute),
                        new Uri(openApi.Url, UriKind.Relative));

                    OpenApiDocument? openApiDocument = await GetDocumentAsync(
                        httpClient,
                        requestUri,
                        openApi.DocumentName,
                        cancellationToken);

                    if (openApiDocument != null)
                    {
                        readResults.Add(openApiDocument);
                    }
                }
            }
        }

        // combine OpenApiDocuments
        OpenApiDocument combined = CombineOpenApiDocuments(new(), readResults);

        return new(combined);
    }

#pragma warning disable MA0051 // Method is too long, but logic is simple enough to keep it together
    private static OpenApiDocument CombineOpenApiDocuments(
#pragma warning restore MA0051
        OpenApiDocument baseDocument,
        List<OpenApiDocument> documents)
    {
        // Create a workspace to register all documents and their components
        baseDocument.Workspace = new();
        foreach (OpenApiDocument doc in documents)
        {
            baseDocument.Workspace.RegisterComponents(doc);
        }

        // Merge components
        foreach (OpenApiDocument doc in documents)
        {
            // paths
            foreach (KeyValuePair<string, IOpenApiPathItem> path in doc.Paths)
            {
                baseDocument.Paths.TryAdd(path.Key, path.Value);
            }

            // webhooks
            if (doc.Webhooks != null)
            {
                if (baseDocument.Webhooks == null)
                {
                    baseDocument.Webhooks
                        = new ConcurrentDictionary<string, IOpenApiPathItem>(doc.Webhooks, StringComparer.Ordinal);
                }
                else
                {
                    foreach (KeyValuePair<string, IOpenApiPathItem> webhook in doc.Webhooks)
                    {
                        baseDocument.Webhooks.TryAdd(webhook.Key, webhook.Value);
                    }
                }
            }

            // components
            if (doc.Components != null)
            {
                if (doc.Components.Schemas != null)
                {
                    foreach (KeyValuePair<string, IOpenApiSchema> schema in doc.Components.Schemas)
                    {
                        baseDocument.AddComponent(schema.Key, schema.Value);
                    }
                }

                if (doc.Components.Parameters != null)
                {
                    foreach (KeyValuePair<string, IOpenApiParameter> parameter in doc.Components.Parameters)
                    {
                        baseDocument.AddComponent(parameter.Key, parameter.Value);
                    }
                }

                if (doc.Components.Responses != null)
                {
                    foreach (KeyValuePair<string, IOpenApiResponse> resp in doc.Components.Responses)
                    {
                        baseDocument.AddComponent(resp.Key, resp.Value);
                    }
                }

                if (doc.Components.RequestBodies != null)
                {
                    foreach (KeyValuePair<string, IOpenApiRequestBody> reqBody in doc.Components.RequestBodies)
                    {
                        baseDocument.AddComponent(reqBody.Key, reqBody.Value);
                    }
                }

                if (doc.Components.Links != null)
                {
                    foreach (KeyValuePair<string, IOpenApiLink> link in doc.Components.Links)
                    {
                        baseDocument.AddComponent(link.Key, link.Value);
                    }
                }

                if (doc.Components.Callbacks != null)
                {
                    foreach (KeyValuePair<string, IOpenApiCallback> callback in doc.Components.Callbacks)
                    {
                        baseDocument.AddComponent(callback.Key, callback.Value);
                    }
                }

                if (doc.Components.PathItems != null)
                {
                    foreach (KeyValuePair<string, IOpenApiPathItem> pathItem in doc.Components.PathItems)
                    {
                        baseDocument.AddComponent(pathItem.Key, pathItem.Value);
                    }
                }

                if (doc.Components.Examples != null)
                {
                    foreach (KeyValuePair<string, IOpenApiExample> example in doc.Components.Examples)
                    {
                        baseDocument.AddComponent(example.Key, example.Value);
                    }
                }

                if (doc.Components.Headers != null)
                {
                    foreach (KeyValuePair<string, IOpenApiHeader> header in doc.Components.Headers)
                    {
                        baseDocument.AddComponent(header.Key, header.Value);
                    }
                }

                if (doc.Components.SecuritySchemes != null)
                {
                    foreach (KeyValuePair<string, IOpenApiSecurityScheme> secScheme in doc.Components.SecuritySchemes)
                    {
                        baseDocument.AddComponent(secScheme.Key, secScheme.Value);
                    }
                }
            }

            // security
            if (doc.Security != null)
            {
                if (baseDocument.Security == null)
                {
                    baseDocument.Security = new List<OpenApiSecurityRequirement>(doc.Security);
                }
                else
                {
                    foreach (OpenApiSecurityRequirement securityRequirement in doc.Security)
                    {
                        baseDocument.Security.Add(securityRequirement);
                    }
                }
            }

            // tags
            if (doc.Tags != null)
            {
                if (baseDocument.Tags == null)
                {
                    baseDocument.Tags = new HashSet<OpenApiTag>(doc.Tags);
                }
                else
                {
                    foreach (OpenApiTag tag in doc.Tags)
                    {
                        baseDocument.Tags.Add(tag);
                    }
                }
            }

            // extensions
            if (doc.Extensions != null)
            {
                if (baseDocument.Extensions == null)
                {
                    baseDocument.Extensions = new Dictionary<string, IOpenApiExtension>(
                        doc.Extensions,
                        StringComparer.Ordinal);
                }
                else
                {
                    foreach (KeyValuePair<string, IOpenApiExtension> extension in doc.Extensions)
                    {
                        baseDocument.Extensions.TryAdd(extension.Key, extension.Value);
                    }
                }
            }

            // metadata
            if (doc.Metadata != null)
            {
                if (baseDocument.Metadata == null)
                {
                    baseDocument.Metadata = new Dictionary<string, object>(doc.Metadata, StringComparer.Ordinal);
                }
                else
                {
                    foreach (KeyValuePair<string, object> metadata in doc.Metadata)
                    {
                        baseDocument.Metadata.TryAdd(metadata.Key, metadata.Value);
                    }
                }
            }
        }

        return baseDocument;
    }

    /// <summary>
    ///     The paths one destination documents; <see cref="Unreadable" /> when it answered no list and no readable
    ///     document, so the read has to be tried again.
    /// </summary>
    internal sealed record DestinationPaths(bool Unreadable, IReadOnlyList<string> Paths);

    public sealed record OpenApiDestination
    {
        public OpenApiDestination(Destination Destination, OpenApiDto[] OpenApiDtos)
        {
            this.Destination = Destination;
            this.OpenApiDtos = OpenApiDtos;
        }

        public Destination Destination { get; init; }
        public OpenApiDto[] OpenApiDtos { get; init; }

        public void Deconstruct(out Destination destination, out OpenApiDto[] openApiDtos)
        {
            destination = this.Destination;
            openApiDtos = this.OpenApiDtos;
        }
    }
}
