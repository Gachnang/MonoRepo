using Gachnang.Core.Api;
using Gachnang.Core.OpenApiTransformers;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;

namespace Gachnang.Core.Extensions;

internal static class OpenApiOptionsExtensions
{
    public static OpenApiOptions ApplySecurityScheme(this OpenApiOptions options)
    {
        return options.AddDocumentTransformer<OAuthSecuritySchemeTransformer>();
    }

    public static OpenApiOptions ApplyStronglyTypedIds(this OpenApiOptions options)
    {
        return options
            .AddSchemaTransformer<StronglyTypedIdsTransformer>()
            .AddOperationTransformer<StronglyTypedIdsTransformer>();
    }

    /// <summary>Applies the documentation comments of the endpoints and their schemas to the document.</summary>
    /// <param name="options">The <see cref="OpenApiOptions" /> to apply the transformers to.</param>
    /// <returns>The same <see cref="OpenApiOptions" /> so that multiple calls can be chained.</returns>
    public static OpenApiOptions ApplyXmlComments(this OpenApiOptions options)
    {
        return options.AddOperationTransformer<XmlCommentTransformer>().AddDocumentTransformer<XmlCommentTransformer>();
    }

    public static OpenApiOptions ApplyRequestLocalization(this OpenApiOptions options)
    {
        return options.AddOperationTransformer<RequestLocalizationTransformer>();
    }

    public static OpenApiOptions ApplyDocumentInfo(this OpenApiOptions options)
    {
        return options.AddDocumentTransformer<DocumentInfoTransformer>();
    }

    public static OpenApiOptions ApplyApiAudience(this OpenApiOptions options, ApiAudience? apiAudience)
    {
        Func<ApiDescription, bool> previousShouldInclude = options.ShouldInclude;
        options.ShouldInclude = description =>
        {
            if (!previousShouldInclude(description))
            {
                return false;
            }

            IEnumerable<ApiAudience> audiences = description.Properties.Values.OfType<ApiAudience>().ToList();
            return !audiences.Any() || (apiAudience.HasValue && audiences.Contains(apiAudience.Value));
        };
        return options;
    }

    public static OpenApiOptions ApplyApiVersion(this OpenApiOptions options, string? version)
    {
        Func<ApiDescription, bool> previousShouldInclude = options.ShouldInclude;
        options.ShouldInclude = description =>
        {
            if (!previousShouldInclude(description))
            {
                return false;
            }

            if (description.Properties.TryGetValue(ApiConsts.ApiVersionPrefix, out object? value) && value is string v)
            {
                return string.IsNullOrEmpty(v) || v.Equals(version, StringComparison.OrdinalIgnoreCase);
            }

            return true;
        };
        return options;
    }
}
