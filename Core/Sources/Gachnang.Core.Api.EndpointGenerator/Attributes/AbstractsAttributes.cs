using Gachnang.Core.Api.EndpointGeneration.Extensions;
using Microsoft.CodeAnalysis;

namespace Gachnang.Core.Api.EndpointGeneration.Attributes;

/// <summary>Fully qualified names and readers for the generator's own endpoint attributes.</summary>
internal static class AbstractsAttributes
{
    internal const string EndpointForRefitAttribute = $"{Constants.OwnNameSpace}.{nameof(EndpointForRefitAttribute)}";

    internal const string ProducesResponseAttribute = $"{Constants.OwnNameSpace}.{nameof(ProducesResponseAttribute)}";
    internal const string ProducesProblemAttribute = $"{Constants.OwnNameSpace}.{nameof(ProducesProblemAttribute)}";

    internal const string ProducesValidationProblemAttribute
        = $"{Constants.OwnNameSpace}.{nameof(ProducesValidationProblemAttribute)}";

    internal const string WithTagsAttribute = $"{Constants.OwnNameSpace}.{nameof(WithTagsAttribute)}";

    internal const string MapApiAudienceAttribute = $"{Constants.OwnNameSpace}.{nameof(MapApiAudienceAttribute)}";
    internal const string HasLocalizationAttribute = $"{Constants.OwnNameSpace}.{nameof(HasLocalizationAttribute)}";

    internal static (INamedTypeSymbol ResponseType, int StatusCode, string? ContentType) GetProducesAttribute(
        AttributeData attributeData)
    {
        INamedTypeSymbol? responseType = attributeData.GetTypeParameter() as INamedTypeSymbol;

        return (responseType!, attributeData.GetConstructorIntValue() ?? 200,
                attributeData.GetConstructorStringValue(1));
    }

    internal static (int StatusCode, string? ContentType) GetProducesProblemAttribute(AttributeData attributeData)
    {
        return (attributeData.GetConstructorIntValue() ?? 400, attributeData.GetConstructorStringValue(1));
    }

    /// <summary>Gets the tag names from a WithTags attribute.</summary>
    internal static IReadOnlyList<string>? GetWithTagsAttribute(AttributeData attributeData)
    {
        return attributeData.GetConstructorStringArray();
    }

    /// <summary>Gets the list of audience names (e.g. "Public", "Private") from a <c>MapApiAudience</c> attribute.</summary>
    internal static IReadOnlyList<string>? GetApiAudiencesAttribute(AttributeData attributeData)
    {
        if (attributeData.ConstructorArguments.Length == 0)
        {
            return null;
        }

        TypedConstant arg = attributeData.ConstructorArguments[0];
        if (arg.Kind != TypedConstantKind.Array || arg.Values.Length == 0)
        {
            return null;
        }

        List<string>? audiences = null;
        foreach (TypedConstant value in arg.Values)
        {
            string? name = GetApiAudienceName(value);
            if (name is null)
            {
                continue;
            }

            audiences ??= new(arg.Values.Length);
            audiences.Add(name);
        }

        return audiences;
    }

    internal static string? GetApiAudienceName(TypedConstant value)
    {
        // Read the enum member name from its symbol
        if (value.Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType && value.Value is not null)
        {
            return enumType
                .GetMembers()
                .OfType<IFieldSymbol>()
                .FirstOrDefault(f => Equals(f.ConstantValue, value.Value))
                ?.Name;
        }

        return null;
    }
}
