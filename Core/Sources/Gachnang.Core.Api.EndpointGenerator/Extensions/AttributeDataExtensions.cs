using Microsoft.CodeAnalysis;

namespace Gachnang.Core.Api.EndpointGeneration.Extensions;

internal static class AttributeDataExtensions
{
    public static ITypeSymbol? GetTypeParameter(this AttributeData attribute, int position = 0)
    {
        if (attribute.AttributeClass!.IsGenericType && attribute.AttributeClass.TypeArguments.Length > position)
        {
            return attribute.AttributeClass.TypeArguments[position];
        }

        return null;
    }

    public static string? GetConstructorStringValue(this AttributeData attribute, int position = 0)
    {
        if (attribute.ConstructorArguments.Length > position)
        {
            string? value = attribute.ConstructorArguments[position].Value as string;
            return string.IsNullOrWhiteSpace(value) ? null : value!.Trim();
        }

        return null;
    }

    public static int? GetConstructorIntValue(this AttributeData attribute, int position = 0)
    {
        if (attribute.ConstructorArguments.Length > position &&
            attribute.ConstructorArguments[position].Value is int value)
        {
            return value;
        }

        return null;
    }

    public static IReadOnlyList<string>? GetConstructorStringArray(this AttributeData attribute, int position = 0)
    {
        if (attribute.ConstructorArguments.Length <= position)
        {
            return null;
        }

        TypedConstant arg = attribute.ConstructorArguments[position];
        if (arg.Kind == TypedConstantKind.Array)
        {
            if (arg.Values.Length == 0)
            {
                return null;
            }

            List<string>? normalized = null;
            foreach (TypedConstant value in arg.Values)
            {
                if (value.Value is not string stringValue)
                {
                    continue;
                }

                string? trimmed = string.IsNullOrEmpty(stringValue) ? null : stringValue;
                if (trimmed is not { Length: > 0 })
                {
                    continue;
                }

                normalized ??= new(arg.Values.Length);
                normalized.Add(trimmed);
            }

            if (normalized is { Count: > 0 })
            {
                return normalized;
            }
        }
        else if (arg.Value is string singleHost && !string.IsNullOrWhiteSpace(singleHost))
        {
            return new[]
            {
                singleHost.Trim(),
            };
        }

        return null;
    }
}
