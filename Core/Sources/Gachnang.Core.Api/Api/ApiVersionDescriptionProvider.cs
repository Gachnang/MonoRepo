using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Api;

/// <summary>
///     Defines a contract for specifying ApiVersion.
/// </summary>
internal sealed class ApiVersionDescriptionProvider : IApiDescriptionProvider
{
    private readonly OpenApiDocumentNameProvider _openApiDocumentNameProvider;
    private readonly ILogger<ApiVersionDescriptionProvider> _logger;

    public ApiVersionDescriptionProvider(
        OpenApiDocumentNameProvider openApiDocumentNameProvider,
        ILogger<ApiVersionDescriptionProvider> logger)
    {
        _openApiDocumentNameProvider = openApiDocumentNameProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public void OnProvidersExecuting(ApiDescriptionProviderContext context)
    {
    }

    /// <inheritdoc />
    public void OnProvidersExecuted(ApiDescriptionProviderContext context)
    {
        foreach (ApiDescription apiDescription in context.Results)
        {
            // Get the API version from the route, default to v1 if no version is specified
            string apiVersion = ApiConsts.ApiVersion1;
            Match match = ApiConsts.ApiVersionRegex.Match(apiDescription.RelativePath ?? string.Empty);
            if (match.Success)
            {
                apiVersion = match.Groups[1].Value;
            }

            apiDescription.Properties[ApiConsts.ApiVersionPrefix] = apiVersion;

            // Log a warning if the API version is not in the list of known API versions
            if (!_openApiDocumentNameProvider.ApiVersions.Contains(apiVersion))
            {
                _logger.LogWarning(
                    "ApiDescription for \"{ApiDescriptionRelativePath}\" has the API-Version \"{ApiVersion}\" defined which is not registered as OpenApi-Document",
                    apiDescription.RelativePath,
                    apiVersion);
            }
        }
    }

    /// <inheritdoc />
    /// Must run before <see cref="ApiAudienceDescriptionProvider"/>.
    public int Order { get; } = 1;
}