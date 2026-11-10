using Gachnang.Core.Api.Extensions;

namespace Gachnang.Core.Api;

/// <summary>Declares a provider for OpenAPI document names based on API audiences and versions.</summary>
internal sealed class OpenApiDocumentNameProvider
{
    /// <summary>Initializes a new instance of the <see cref="OpenApiDocumentNameProvider" /> class.</summary>
    /// <param name="apiAudiences">
    ///     An optional array of <see cref="ApiAudience" /> values representing the intended audiences
    ///     for the API.  If not provided, defaults to include both <see cref="ApiAudience.Public" /> and
    ///     <see cref="ApiAudience.Private" />.
    /// </param>
    /// <param name="apiVersions">
    ///     An optional array of <see cref="string" /> values representing the supported API
    ///     versions.  If not provided, defaults to a single version with a value of 1.
    /// </param>
    public OpenApiDocumentNameProvider(ApiAudience[]? apiAudiences = null, string[]? apiVersions = null)
    {
        ApiAudiences = apiAudiences ?? [ApiAudience.Public, ApiAudience.Private];
        ApiVersions = apiVersions ?? [ApiConsts.ApiVersion1];
    }

    /// <summary>The defined API audiences.</summary>
    public ApiAudience[] ApiAudiences { get; internal set; }

    /// <summary>The defined API versions.</summary>
    public string[] ApiVersions { get; internal set; }

    /// <summary>Gets all combinations of API audiences and versions with their corresponding OpenAPI document names.</summary>
    public IEnumerable<OpenApiDocumentNames> GetDocumentNames()
    {
        foreach (ApiAudience apiAudience in ApiAudiences)
        {
            foreach (string apiVersion in ApiVersions)
            {
                yield return new(apiAudience, apiVersion, GetDocumentName(apiAudience, apiVersion));
            }
        }
    }

    /// <summary>Generates a document name based on the specified API audience and version.</summary>
    /// <param name="apiAudience">The target audience for the API.</param>
    /// <param name="apiVersion">The version of the API.</param>
    public static string GetDocumentName(ApiAudience apiAudience, string apiVersion)
    {
        return $"{apiAudience.ToStringFast()}-{apiVersion}".ToLowerInvariant();
    }

    /// <summary>
    ///     Represents the names and associated metadata for an OpenAPI document, including its audience, version, and
    ///     document name.
    /// </summary>
    public sealed record OpenApiDocumentNames
    {
        /// <summary>
        ///     Represents the names and associated metadata for an OpenAPI document, including its audience, version, and
        ///     document name.
        /// </summary>
        /// <param name="ApiAudience">The target audience for the API, represented as an <see cref="Api.ApiAudience" /> instance.</param>
        /// <param name="ApiVersion">The version of the API.</param>
        /// <param name="DocumentName">
        ///     The name of the OpenAPI document, typically used to identify the document in a collection of
        ///     API specifications.
        /// </param>
        public OpenApiDocumentNames(ApiAudience ApiAudience, string ApiVersion, string DocumentName)
        {
            this.ApiAudience = ApiAudience;
            this.ApiVersion = ApiVersion;
            this.DocumentName = DocumentName;
        }

        /// <summary>The target audience for the API, represented as an <see cref="Api.ApiAudience" /> instance.</summary>
        public ApiAudience ApiAudience { get; init; }

        /// <summary>The version of the API, represented as an <see cref="string" /> instance.</summary>
        public string ApiVersion { get; init; }

        /// <summary>
        ///     The name of the OpenAPI document, typically used to identify the document in a collection of
        ///     API specifications.
        /// </summary>
        public string DocumentName { get; init; }

        public void Deconstruct(out ApiAudience apiAudience, out string apiVersion, out string documentName)
        {
            apiAudience = ApiAudience;
            apiVersion = ApiVersion;
            documentName = DocumentName;
        }
    }
}