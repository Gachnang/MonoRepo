using Gachnang.Core.XmlComments;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Gachnang.Core.OpenApiTransformers;

internal sealed class XmlCommentTransformer : IOpenApiOperationTransformer, IOpenApiDocumentTransformer
{
    private readonly XmlCommentSchemaRegistry _schemas;

    public XmlCommentTransformer(XmlCommentSchemaRegistry schemas)
    {
        _schemas = schemas;
    }

    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (document.Components?.Schemas is null)
        {
            return Task.CompletedTask;
        }

        foreach ((string schemaId, IOpenApiSchema schema) in document.Components.Schemas)
        {
            XmlCommentSchema? xmlSchema = _schemas.Find(schemaId);
            if (xmlSchema is null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(schema.Description) && !string.IsNullOrEmpty(xmlSchema.Summary))
            {
                schema.Description = xmlSchema.Summary;
            }

            if (schema.Properties is null)
            {
                continue;
            }

            foreach (XmlCommentProperty property in xmlSchema.Properties)
            {
                IOpenApiSchema? propertySchema = FindProperty(schema, property.Name);
                if (string.IsNullOrEmpty(property.Description) ||
                    propertySchema is null ||
                    !string.IsNullOrEmpty(propertySchema.Description))
                {
                    continue;
                }

                propertySchema.Description = property.Description;
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        List<XmlComment> xmlComments
            = context.Description.ActionDescriptor.EndpointMetadata.OfType<XmlComment>().ToList();

        foreach (XmlComment xmlComment in xmlComments)
        {
            if (!string.IsNullOrEmpty(xmlComment.Summary))
            {
                operation.Summary = xmlComment.Summary;
            }

            if (!string.IsNullOrEmpty(xmlComment.Description))
            {
                operation.Description = xmlComment.Description;
            }

            if (!string.IsNullOrEmpty(xmlComment.Remarks))
            {
                // The remarks extend, they do not replace, an already documented description.
                operation.Description = string.IsNullOrEmpty(operation.Description)
                    ? xmlComment.Remarks
                    : $"{operation.Description}{Environment.NewLine}{xmlComment.Remarks}";
            }

            if (xmlComment.Parameters.Count == 0)
            {
                continue;
            }

            operation.Parameters ??= new List<IOpenApiParameter>();
            foreach (XmlParameterComment xmlParameter in xmlComment.Parameters)
            {
                if (string.IsNullOrEmpty(xmlParameter.Description))
                {
                    continue;
                }

                // Like properties, parameters are matched ignoring the case of the first segment.
                operation.Parameters.FirstOrDefault(p =>
                        p.Name != null && p.Name.Equals(xmlParameter.Name, StringComparison.OrdinalIgnoreCase))
                    ?.Description = xmlParameter.Description;
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    ///     The schema of a property of <paramref name="schema" />. The document names its properties by the JSON naming
    ///     policy (camelCase by default) while the documentation carries the property name of the type, so they are matched
    ///     ignoring the case. A property renamed by <c>JsonPropertyName</c> is not followed.
    /// </summary>
    private static IOpenApiSchema? FindProperty(IOpenApiSchema schema, string name)
    {
        return schema.Properties != null && schema.Properties.TryGetValue(name, out IOpenApiSchema? propertySchema)
            ? propertySchema
            : schema.Properties?.FirstOrDefault(pair => pair.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
                .Value;
    }
}
