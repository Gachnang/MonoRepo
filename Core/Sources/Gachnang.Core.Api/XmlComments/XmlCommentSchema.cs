using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.XmlComments;

/// <summary>Documentation of a schema (an object requested or returned by an endpoint) contributed by one assembly.</summary>
public sealed class XmlCommentSchema
{
    /// <summary>Documentation of a schema (an object requested or returned by an endpoint) contributed by one assembly.</summary>
    /// <param name="id">The schema id as used by the OpenAPI document.</param>
    /// <param name="summary">The documentation of the object itself.</param>
    /// <param name="properties">The documentation of the properties of the object.</param>
    public XmlCommentSchema(string id, string? summary, IReadOnlyList<XmlCommentProperty> properties)
    {
        Id = id;
        Summary = summary;
        Properties = properties;
    }

    /// <summary>The schema id as used by the OpenAPI document.</summary>
    public string Id { get; }

    /// <summary>The documentation of the object itself.</summary>
    public string? Summary { get; }

    /// <summary>The documentation of the properties of the object.</summary>
    public IReadOnlyList<XmlCommentProperty> Properties { get; }
}

/// <summary>Documentation of a single property of a schema.</summary>
[SuppressMessage(
    "MA0048",
    "MA0048",
    Justification
        = "Cohesive schema-contract type: the property documentation of XmlCommentSchema, kept in the same file as the schema it belongs to; splitting it would fragment one public contract.")]
public sealed class XmlCommentProperty
{
    /// <summary>Documentation of a single property of a schema.</summary>
    /// <param name="name">
    ///     The CLR property name. Properties renamed with <c>JsonPropertyName</c> are not followed, so such a
    ///     property is never documented.
    /// </param>
    /// <param name="description">The documentation of the property.</param>
    public XmlCommentProperty(string name, string? description)
    {
        Name = name;
        Description = description;
    }

    /// <summary>The CLR property name; properties renamed with <c>JsonPropertyName</c> are not followed.</summary>
    public string Name { get; }

    /// <summary>The documentation of the property.</summary>
    public string? Description { get; }
}

/// <summary>Provides the documented schemas contributed by one assembly to the <see cref="XmlCommentSchemaRegistry" />.</summary>
[SuppressMessage(
    "MA0048",
    "MA0048",
    Justification
        = "Cohesive schema-contract type: the contribution contract that XmlCommentSchemaRegistry aggregates, kept next to the registry that consumes it.")]
public interface IXmlCommentSchemaSource
{
    /// <summary>The documented schemas contributed by the assembly, independent of how many endpoints reference them.</summary>
    IEnumerable<XmlCommentSchema> Schemas { get; }
}

/// <summary>
///     The documentation of every known schema. Aggregates the contributions of all registered
///     <see cref="IXmlCommentSchemaSource" /> instances once, when it is first resolved.
/// </summary>
[SuppressMessage(
    "MA0048",
    "MA0048",
    Justification
        = "Cohesive schema-contract type: aggregates the IXmlCommentSchemaSource contributions, kept next to the contract it consumes in one schema-contract file.")]
public sealed class XmlCommentSchemaRegistry
{
    private readonly List<string> _duplicates = [];
    private readonly Dictionary<string, XmlCommentSchema> _schemas = new(StringComparer.Ordinal);

    /// <summary>Creates the registry from every schema source registered in the container.</summary>
    /// <param name="sources">The documented schemas contributed by all assemblies.</param>
    public XmlCommentSchemaRegistry(IEnumerable<IXmlCommentSchemaSource> sources)
    {
        foreach (XmlCommentSchema schema in sources.SelectMany(static source => source.Schemas))
        {
            if (_schemas.TryAdd(schema.Id, schema))
            {
                continue;
            }

            _duplicates.Add(schema.Id);
        }
    }

    /// <summary>The ids documented by more than one source; for those the first registration won.</summary>
    public IReadOnlyList<string> Duplicates => _duplicates;

    /// <summary>Looks up the documentation of the schema with the given id.</summary>
    /// <param name="schemaId">The schema id as used by the OpenAPI document.</param>
    /// <returns>The documentation or null when nothing is registered for the id.</returns>
    public XmlCommentSchema? Find(string schemaId)
    {
        return _schemas.TryGetValue(schemaId, out XmlCommentSchema? schema) ? schema : null;
    }
}
