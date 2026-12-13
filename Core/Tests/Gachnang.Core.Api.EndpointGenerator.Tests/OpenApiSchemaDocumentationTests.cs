using Gachnang.Core.OpenApiTransformers;
using Gachnang.Core.XmlComments;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Tests for applying the registered schema documentation to an OpenAPI document. The document names its schema
///     properties by the JSON naming policy (camelCase) while the documentation carries the property name of the type.
/// </summary>
public class OpenApiSchemaDocumentationTests
{
    /// <summary>Builds a document holding <paramref name="schema" /> with its properties named by the JSON naming policy.</summary>
    private static OpenApiDocument CreateDocument(
        XmlCommentSchema schema,
        params (string Name, string? Description)[] properties)
    {
        return new()
        {
            Components = new()
            {
                Schemas = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
                {
                    [schema.Id] = new OpenApiSchema
                    {
                        Properties = properties.ToDictionary(
                            property => property.Name,
                            property => (IOpenApiSchema)new OpenApiSchema
                            {
                                Description = property.Description,
                            },
                            StringComparer.Ordinal),
                    },
                },
            },
        };
    }

    private static async Task TransformAsync(OpenApiDocument document, XmlCommentSchema schema)
    {
        OpenApiDocumentTransformerContext context = new()
        {
            ApplicationServices = new ServiceCollection().BuildServiceProvider(),
            DocumentName = "v1",
            DescriptionGroups = [],
        };

        await new XmlCommentTransformer(new([new TestSchemaSource([schema])])).TransformAsync(
            document,
            context,
            CancellationToken.None);
    }

    /// <summary>A documented property of a registered schema gets its description.</summary>
    [Fact]
    public async Task CamelCaseSchemaProperty_GetsTheDocumentedDescription()
    {
        XmlCommentSchema schema = new("CamelCaseDto", "A documented object.", [new("LongUrl", "The long url.")]);
        OpenApiDocument document = CreateDocument(schema, ("longUrl", null));

        await TransformAsync(document, schema);

        Assert.Equal("A documented object.", document.Components?.Schemas?["CamelCaseDto"].Description);
        Assert.Equal("The long url.", document.Components?.Schemas?["CamelCaseDto"].Properties?["longUrl"].Description);
    }

    /// <summary>A property already described by the model metadata keeps its description.</summary>
    [Fact]
    public async Task AlreadyDescribedSchemaProperty_KeepsItsDescription()
    {
        XmlCommentSchema schema = new("DescribedDto", "A documented object.", [new("Name", "The documented name.")]);
        OpenApiDocument document = CreateDocument(schema, ("name", "The generated description."));

        await TransformAsync(document, schema);

        Assert.Equal(
            "The generated description.",
            document.Components?.Schemas?["DescribedDto"].Properties?["name"].Description);
    }

    /// <summary>An undocumented property is left alone.</summary>
    [Fact]
    public async Task UndocumentedSchemaProperty_KeepsWithoutDescription()
    {
        XmlCommentSchema schema = new("UndocumentedDto", "A documented object.", []);
        OpenApiDocument document = CreateDocument(schema, ("unknown", null));

        await TransformAsync(document, schema);

        Assert.Null(document.Components?.Schemas?["UndocumentedDto"].Properties?["unknown"].Description);
    }

    /// <summary>A <see cref="IXmlCommentSchemaSource" /> over a fixed list of documented schemas.</summary>
    private sealed class TestSchemaSource : IXmlCommentSchemaSource
    {
        /// <summary>A <see cref="IXmlCommentSchemaSource" /> over a fixed list of documented schemas.</summary>
        public TestSchemaSource(IEnumerable<XmlCommentSchema> schemas)
        {
            Schemas = schemas;
        }

        public IEnumerable<XmlCommentSchema> Schemas { get; }
    }
}
