using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Gachnang.Core.OpenApiTransformers;

/// <summary>
///     Writes the configured <see cref="OpenApiOption.OpenApiDocumentOptions" /> title and description into every
///     OpenAPI document, leaving the framework default where a value is unset or empty.
/// </summary>
internal sealed class DocumentInfoTransformer : IOpenApiDocumentTransformer
{
    private readonly OpenApiOption _options;

    public DocumentInfoTransformer(IOptions<OpenApiOption> options)
    {
        _options = options.Value;
    }

    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(_options.Document.Title))
        {
            document.Info.Title = _options.Document.Title;
        }

        if (!string.IsNullOrEmpty(_options.Document.Description))
        {
            document.Info.Description = _options.Document.Description;
        }

        return Task.CompletedTask;
    }
}
