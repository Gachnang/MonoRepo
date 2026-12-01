using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Gachnang.Core.OpenApiTransformers;

/// <summary>
///     Writes the configured <see cref="OpenApiOption.OpenApiDocumentOptions" /> title and description into every
///     OpenAPI document, leaving the framework default where a value is unset.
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
        if (_options.Document.Title != null)
        {
            document.Info.Title = _options.Document.Title;
        }

        if (_options.Document.Description != null)
        {
            document.Info.Description = _options.Document.Description;
        }

        return Task.CompletedTask;
    }
}
