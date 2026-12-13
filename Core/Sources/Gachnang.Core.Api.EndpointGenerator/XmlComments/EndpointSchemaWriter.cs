using System.Collections.Immutable;
using System.Text;
using Gachnang.Core.Api.EndpointGeneration.Data;
using Gachnang.Core.Api.EndpointGeneration.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Gachnang.Core.Api.EndpointGeneration.XmlComments;

/// <summary>
///     Collects the schema documentation - the object itself and its properties - of the objects an endpoint requests
///     or returns, and writes it as a generated <c>IXmlCommentSchemaSource</c> implementation. Each schema is written
///     once, no matter how many endpoints use it.
/// </summary>
internal static class EndpointSchemaWriter
{
    /// <summary>
    ///     Collects the documentation of every object requested or returned by <paramref name="endpoints" />. Schemas
    ///     without any documentation are skipped.
    /// </summary>
    /// <param name="endpoints">The endpoints whose objects are collected.</param>
    /// <param name="xmlDocComments">The documentation lookup of the referenced projects.</param>
    /// <param name="isSchemaParameter">Whether a parameter carries a schema instead of being bound as route or header.</param>
    internal static IReadOnlyList<Schema> CollectSchemas(
        ImmutableArray<Endpoint> endpoints,
        ImmutableDictionary<string, XmlComment> xmlDocComments,
        Func<RefitParameter, bool> isSchemaParameter)
    {
        SortedDictionary<string, Schema> schemas = new(StringComparer.Ordinal);
        HashSet<ITypeSymbol> seen = new(SymbolEqualityComparer.Default);

        foreach (Endpoint endpoint in endpoints)
        {
            foreach (RefitMethod method in endpoint.RefitMethods)
            {
                Collect(schemas, seen, method.ProducesType, xmlDocComments);
                foreach (RefitParameter parameter in method.Parameters)
                {
                    if (isSchemaParameter(parameter))
                    {
                        Collect(schemas, seen, parameter.ParameterSymbol.Type, xmlDocComments);
                    }
                }
            }
        }

        return [.. schemas.Values];
    }

    /// <summary>Appends the generated <see cref="Constants.SchemaSourceClassName" /> class for <paramref name="schemas" />.</summary>
    /// <param name="sb">The builder of the generated register file.</param>
    /// <param name="schemas">The schemas collected for the assembly.</param>
    internal static void AppendSourceClass(StringBuilder sb, IReadOnlyList<Schema> schemas)
    {
        sb
            .AppendIndentedLine("/// <summary>")
            .AppendIndentedLine(
                "/// Provides the documented schemas of the endpoints to the <see cref=\"XmlCommentSchemaRegistry\" />.")
            .AppendIndentedLine("/// </summary>")
            .AppendIndentedLine("[ExcludeFromCodeCoverage]")
            .AppendIndentedLine("[DebuggerNonUserCode]")
            .AppendIndented("internal sealed class ")
            .Append(Constants.SchemaSourceClassName)
            .AppendIndentedLine(" : IXmlCommentSchemaSource")
            .AppendIndentedLine("{")
            .IncreaseIndentation()
            .AppendIndentedLine("/// <inheritdoc />")
            .AppendIndentedLine("public IEnumerable<XmlCommentSchema> Schemas { get; } = [")
            .IncreaseIndentation();

        for (int i = 0; i < schemas.Count; i++)
        {
            AppendRegistration(sb, schemas[i], i == schemas.Count - 1);
        }

        sb.DecreaseIndentation().AppendIndentedLine("];").DecreaseIndentation().AppendIndentedLine("}");
    }

    /// <summary>The publicly readable instance properties of the type and its base types.</summary>
    internal static IEnumerable<IPropertySymbol> GetPublicProperties(ITypeSymbol type)
    {
        for (ITypeSymbol? current = type; current is not null && current.SpecialType != SpecialType.System_Object;)
        {
            foreach (IPropertySymbol property in current
                         .GetMembers()
                         .OfType<IPropertySymbol>()
                         .Where(p => p is
                             {
                                 DeclaredAccessibility: Accessibility.Public, IsStatic: false,
                                 IsIndexer: false,
                             } &&
                             p.GetMethod is not null))
            {
                yield return property;
            }

            current = current.BaseType;
        }
    }

    /// <summary>
    ///     The documentation of a property of <paramref name="type" />. Properties implemented with
    ///     <c>&lt;inheritdoc /&gt;</c> carry no documentation themselves, so the documentation of the equally named property
    ///     of a base type or interface is used.
    /// </summary>
    internal static string? GetPropertyDescription(
        ITypeSymbol type,
        IPropertySymbol property,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        string? description = ResolveComment(property, xmlDocComments)?.Summary;
        if (!string.IsNullOrEmpty(description))
        {
            return description;
        }

        foreach (ITypeSymbol declaredBy in GetDeclaredTypes(type))
        {
            if (declaredBy.Equals(type, SymbolEqualityComparer.Default))
            {
                continue;
            }

            description = declaredBy
                .GetMembers(property.Name)
                .OfType<IPropertySymbol>()
                .Select(declared => ResolveComment(declared, xmlDocComments)?.Summary)
                .FirstOrDefault(summary => !string.IsNullOrEmpty(summary));

            if (!string.IsNullOrEmpty(description))
            {
                return description;
            }
        }

        return null;
    }

    /// <summary>Resolves the documentation of a symbol from the AdditionalFiles docs, falling back to inline docs.</summary>
    internal static XmlComment? ResolveComment(ISymbol symbol, ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        return XmlCommentTransformer.GetFromLookup(symbol, xmlDocComments) ?? XmlCommentTransformer.ParseInline(symbol);
    }

    /// <summary>Appends the documentation entry of a single schema, one property per line.</summary>
    private static void AppendRegistration(StringBuilder sb, Schema schema, bool isLast)
    {
        string end = isLast ? ")" : "),";

        sb
            .AppendIndented("new XmlCommentSchema(")
            .Append(SymbolDisplay.FormatLiteral(schema.Id, true))
            .Append(", ")
            .Append(schema.Summary is null ? "null" : SymbolDisplay.FormatLiteral(schema.Summary, true))
            .Append(", ");

        if (schema.Properties.Count == 0)
        {
            sb.Append("Array.Empty<XmlCommentProperty>()").AppendLine(end);
            return;
        }

        sb.AppendLine("new XmlCommentProperty[]{").IncreaseIndentation();

        for (int i = 0; i < schema.Properties.Count; i++)
        {
            sb
                .AppendIndented("new XmlCommentProperty(")
                .Append(SymbolDisplay.FormatLiteral(schema.Properties[i].Name, true))
                .Append(", ")
                .Append(SymbolDisplay.FormatLiteral(schema.Properties[i].Description!, true))
                .AppendLine(i == schema.Properties.Count - 1 ? ")" : "),");
        }

        sb.DecreaseIndentation().AppendIndented("}").AppendLine(end);
    }

    /// <summary>Collects the schema of <paramref name="type" /> and the schemas of its property types.</summary>
    private static void Collect(
        SortedDictionary<string, Schema> schemas,
        HashSet<ITypeSymbol> seen,
        ITypeSymbol? type,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        if (type is null || !seen.Add(type))
        {
            return;
        }

        string? schemaId = IsSchemaType(type);
        if (string.IsNullOrEmpty(schemaId))
        {
            // Framework types, primitives and enums have no own schema; their type arguments can still have one.
            if (type is INamedTypeSymbol { IsGenericType: true } arguments)
            {
                foreach (ITypeSymbol argument in arguments.TypeArguments)
                {
                    Collect(schemas, seen, argument, xmlDocComments);
                }
            }

            return;
        }

        List<XmlParameterComment> properties = new();
        foreach (IPropertySymbol property in GetPublicProperties(type))
        {
            string? description = GetPropertyDescription(type, property, xmlDocComments);
            if (!string.IsNullOrEmpty(description))
            {
                properties.Add(new(property.Name, description, null, null));
            }

            Collect(schemas, seen, property.Type, xmlDocComments);
        }

        string? summary = ResolveComment(type, xmlDocComments)?.Summary;
        if (string.IsNullOrEmpty(summary) && properties.Count == 0)
        {
            return;
        }

        // Already collected through another endpoint or property: the first one wins.
        if (!schemas.ContainsKey(schemaId!))
        {
            schemas[schemaId!] = new(schemaId!, summary, properties);
        }
    }

    /// <summary>
    ///     The OpenAPI schema id of <paramref name="type" />, or null when the type has no own schema (primitives, enums,
    ///     framework types).
    /// </summary>
    private static string? IsSchemaType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || named.TypeKind == TypeKind.Enum)
        {
            return null;
        }

        string name = named.Name;
        if (named.ContainingType is not null)
        {
            name = $"{named.ContainingType.Name}_{name}";
        }

        if (named.IsGenericType)
        {
            name = $"{name}Of{string.Join("And", named.TypeArguments.Select(a => IsSchemaType(a) ?? a.Name))}";
        }

        // Framework types are inlined by the OpenAPI generator and never appear as their own schema.
        string ns = named.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        return ns.Length == 0 ||
            ns.Equals("System", StringComparison.Ordinal) ||
            ns.StartsWith("System.", StringComparison.Ordinal)
                ? null
                : name;
    }

    /// <summary>The type itself, its base types and all interfaces it implements.</summary>
    private static IEnumerable<ITypeSymbol> GetDeclaredTypes(ITypeSymbol type)
    {
        for (ITypeSymbol? current = type;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            yield return current;
        }

        foreach (INamedTypeSymbol handledInterface in type.AllInterfaces)
        {
            yield return handledInterface;
        }
    }

    /// <summary>The documentation of one schema, keyed by its OpenAPI schema id.</summary>
    internal sealed class Schema
    {
        /// <summary>The documentation of one schema, keyed by its OpenAPI schema id.</summary>
        public Schema(string id, string? summary, IReadOnlyList<XmlParameterComment> properties)
        {
            Id = id;
            Summary = summary;
            Properties = properties;
        }

        public string Id { get; }

        public string? Summary { get; }

        public IReadOnlyList<XmlParameterComment> Properties { get; }
    }
}
