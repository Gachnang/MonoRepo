namespace Gachnang.Core.Api;

/// <summary>Defines a OpenApiDocument-Endpoint.</summary>
public sealed class OpenApiDto
{
    /// <summary>The route to access the OpenAPI document list.</summary>
    public const string Route = "openapi";

    /// <summary>The audience of the API-Document.</summary>
    public string ApiAudience { get; set; } = string.Empty;

    /// <summary>The version of the API-Document.</summary>
    public string ApiVersion { get; set; } = string.Empty;

    /// <summary>The name of the API-Document.</summary>
    public string DocumentName { get; set; } = string.Empty;

    /// <summary>The URL to access the OpenAPI document.</summary>
    public string Url { get; set; } = string.Empty;
}