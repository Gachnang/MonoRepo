using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Gachnang.Core.Extensions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Gachnang.Core.OpenApiTransformers;

internal sealed class StronglyTypedIdsTransformer : IOpenApiSchemaTransformer, IOpenApiOperationTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        // for query parameters only
        if (operation.Parameters == null)
        {
            return Task.CompletedTask;
        }

        foreach (ApiParameterDescription parameter in context.Description.ParameterDescriptions)
        {
            Type currentType = parameter.Type;

            if (!TryGetMappedSchemaForStronglyTypedId(currentType, out OpenApiSchema? newSchema))
            {
                continue;
            }

            if (!operation.Parameters.TryFindIndex(
                    p => string.Equals(p.Name, parameter.Name, StringComparison.Ordinal),
                    out int parameterIndex))
            {
                continue;
            }

            IOpenApiParameter oldParameter = operation.Parameters[parameterIndex];

            if (oldParameter is OpenApiParameter openApiOldParameter)
            {
                if (openApiOldParameter.Schema is OpenApiSchema openApiOldParameterSchema)
                {
                    openApiOldParameterSchema.Type = newSchema.Type!;
                    openApiOldParameterSchema.Format = newSchema.Format!;
                }
            }
            else
            {
                throw new InvalidOperationException("Unexpected parameter schema type.");
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        // for return types and route parameters only
        if (context.JsonPropertyInfo == null)
        {
            return Task.CompletedTask;
        }

        Type currentType = context.JsonPropertyInfo.PropertyType;

        if (TryGetMappedSchemaForStronglyTypedId(currentType, out OpenApiSchema? newSchema))
        {
            schema.Type = newSchema.Type!;
            schema.Format = newSchema.Format!;
        }

        return Task.CompletedTask;
    }

    // Helper: checks if the provided type is a strongly-typed id (struct with single `Value` property)
    // and returns the mapped OpenApiSchema for the underlying primitive type.
    private static bool TryGetMappedSchemaForStronglyTypedId(
        Type type,
        [NotNullWhen(true)] out OpenApiSchema? mappedSchema)
    {
        mappedSchema = null;

        if (type.IsClass)
        {
            // stronglyTypeIds are structs
            return false;
        }

        bool isNullable = type.IsNullable();
        if (isNullable)
        {
            type = Nullable.GetUnderlyingType(type)!;
        }

        PropertyInfo[] properties = type.GetProperties();
        if (properties.Length != 1 || !properties[0].Name.Equals("Value", StringComparison.Ordinal))
        {
            // stronglyTypeIds only have one property: The value
            return false;
        }

        Type valueType = properties[0].PropertyType;
        Type target = isNullable ? typeof(Nullable<>).MakeGenericType(valueType) : valueType;

        mappedSchema = target.MapTypeToOpenApiPrimitiveType();
        return true;
    }
}
