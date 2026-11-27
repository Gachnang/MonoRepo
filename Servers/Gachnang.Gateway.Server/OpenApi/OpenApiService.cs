using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Gachnang.Core.Api;
using static Gachnang.Gateway.OpenApi.ReverseProxyDocumentConfig.Cluster;

namespace Gachnang.Gateway.OpenApi;

internal sealed class OpenApiService : IDisposable
{
    private readonly ActivitySource _activitySource = new(nameof(Gachnang));
    private readonly IOptions<ReverseProxyDocumentConfig> _config;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<OpenApiService> _logger;

    private readonly IMemoryCache _memoryCache;

    /// <summary>The paths of a document, with the bytes they were read from, keyed by the url of that document.</summary>
    private readonly ConcurrentDictionary<string, CachedDocumentPaths> _documentPaths = new(StringComparer.Ordinal);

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
                // get OpenApiDto
                string clientName = $"{clusterKey}_{destinationKey}";
                HttpClient httpClient = _httpClientFactory.CreateClient(clientName);
                Uri requestUri = new(new(destination.Address, UriKind.Absolute), destination.OpenApi);
                try
                {
                    OpenApiDto[]? openApiDtos =
                        (await httpClient.GetFromJsonAsync<OpenApiDto[]>(requestUri, cancellationToken))
                        // filter result: only get the ones matching the defined audiences
                        ?.Where(openApi =>
                            destination
                                .Audience?.Split(";")
                                .Contains(openApi.ApiAudience, StringComparer.OrdinalIgnoreCase) ==
                            true)
                        .ToArray();
                    if (openApiDtos != null)
                    {
                        resultEntry.Add(destinationKey, new(destination, openApiDtos));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load OpenApiDto '{OpenApiDocumentPaths}'", requestUri.ToString());
                }
            }

            result.Add(clusterKey, resultEntry);
        }

        return result;
    }

    /// <summary>Reads the path of every documented operation of every destination, keyed by cluster.</summary>
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetOperationPathsAsync(
        CancellationToken cancellationToken = default)
    {
        Dictionary<string, IReadOnlyList<string>> result = new(StringComparer.Ordinal);
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, OpenApiDestination>> openApiDtos =
            await GetOpenApiDocumentsAsync(cancellationToken);

        // foreach cluster
        foreach ((string clusterKey, IReadOnlyDictionary<string, OpenApiDestination> destinations) in openApiDtos)
        {
            List<string> paths = [];

            // foreach destination
            foreach ((string destinationKey, OpenApiDestination openApiDestination) in destinations)
            {
                HttpClient httpClient = _httpClientFactory.CreateClient($"{clusterKey}_{destinationKey}");

                // foreach OpenApi-Document of the destination
                foreach (OpenApiDto openApi in openApiDestination.OpenApiDtos)
                {
                    Uri requestUri = new(
                        new(openApiDestination.Destination.Address, UriKind.Absolute),
                        new Uri(openApi.Url, UriKind.Relative));
                    paths.AddRange(
                        await GetDocumentPathsAsync(httpClient, requestUri, openApi.DocumentName, cancellationToken));
                }
            }

            result.Add(
                clusterKey,
                paths
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .ToList());
        }

        return result;
    }

    /// <summary>The paths of the operations a single OpenAPI document of a destination documents, empty when it cannot
    ///     be read.</summary>
    private async Task<string[]> GetDocumentPathsAsync(
        HttpClient httpClient,
        Uri requestUri,
        string documentName,
        CancellationToken cancellationToken)
    {
        try
        {
            string key = requestUri.ToString();
            byte[] document = await httpClient.GetByteArrayAsync(requestUri, cancellationToken);
            byte[] hash = SHA256.HashData(document);

            // the route refresh asks for every document every 10 s, and a parse costs the size of the upstream api -
            // an unchanged document therefore costs the request, not the parse
            if (_documentPaths.TryGetValue(key, out CachedDocumentPaths? cached) &&
                cached.Hash.AsSpan().SequenceEqual(hash))
            {
                return cached.Paths;
            }

            ReadResult readResult = await OpenApiDocument.LoadAsync(
                new MemoryStream(document),
                OpenApiConstants.Json,
                cancellationToken: cancellationToken);

            string[] paths =
                readResult.Document?.Paths.Select(path => path.Key).Where(path => path.Length > 1).ToArray() ?? [];
            _documentPaths[key] = new CachedDocumentPaths(hash, paths);
            return paths;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to load OpenApiDocument {OpenApiDocumentName} at '{OpenApiDocumentPath}'",
                documentName,
                requestUri.ToString());

            return [];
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
        List<ReadResult> readResults = new();
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, OpenApiDestination>> openApiDtos =
            await GetOpenApiDocumentsAsync(cancellationToken);
        foreach ((string clusterKey, IReadOnlyDictionary<string, OpenApiDestination> destinations) in openApiDtos)
        {
            foreach ((string destinationKey, OpenApiDestination openApiDestination) in destinations)
            {
                foreach (OpenApiDto openApi in openApiDestination.OpenApiDtos.Where(openApi =>
                             openApi.DocumentName.Equals(documentName, StringComparison.OrdinalIgnoreCase)))
                {
                    // request
                    string clientName = $"{clusterKey}_{destinationKey}";
                    HttpClient httpClient = _httpClientFactory.CreateClient(clientName);
                    Uri requestUri = new(
                        new(openApiDestination.Destination.Address, UriKind.Absolute),
                        new Uri(openApi.Url, UriKind.Relative));
                    try
                    {
                        Stream stream = await httpClient.GetStreamAsync(requestUri, cancellationToken);
                        ReadResult openApiDocument = await OpenApiDocument.LoadAsync(
                            stream,
                            OpenApiConstants.Json,
                            cancellationToken: cancellationToken);

                        readResults.Add(openApiDocument);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to load OpenApiDocument {OpenApiDocumentName} at '{OpenApiDocumentPath}'",
                            documentName,
                            requestUri.ToString());
                    }
                }
            }
        }

        // combine OpenApiDocuments
        OpenApiDocument combined = CombineOpenApiDocuments(
            new(),
            readResults.Where(result => result.Document != null).Select(result => result.Document!).ToList());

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
                    baseDocument.Webhooks =
                        new ConcurrentDictionary<string, IOpenApiPathItem>(doc.Webhooks, StringComparer.Ordinal);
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

    private sealed record CachedDocumentPaths(byte[] Hash, string[] Paths);

    public sealed record OpenApiDestination
    {
        public OpenApiDestination(Destination Destination, OpenApiDto[] OpenApiDtos)
        {
            this.Destination = Destination;
            this.OpenApiDtos = OpenApiDtos;
        }

        public Destination Destination { get; init; }
        public OpenApiDto[] OpenApiDtos { get; init; }

        public void Deconstruct(out Destination Destination, out OpenApiDto[] OpenApiDtos)
        {
            Destination = this.Destination;
            OpenApiDtos = this.OpenApiDtos;
        }
    }
}