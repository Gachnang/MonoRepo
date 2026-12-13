using System.Text.RegularExpressions;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Tests for the schema documentation written to the register and for the parameter documentation of bound query
///     objects, both of which feed the OpenAPI descriptions.
/// </summary>
public class SchemaTests
{
    private const string Header = "using System;\n" +
        "using System.Collections.Generic;\n" +
        "using System.IO;\n" +
        "using System.Threading;\n" +
        "using System.Threading.Tasks;\n" +
        "using Refit;\n" +
        "using Gachnang.Core.Api;\n\n";

    /// <summary>Types shared by the tests: a documented interface, a DTO implementing it and a body type.</summary>
    private const string Types = """
                                 namespace TestNs
                                 {
                                     /// <summary>A feature.</summary>
                                     public sealed class FeatureDto : IFeature
                                     {
                                         /// <inheritdoc />
                                         public int Id { get; set; }

                                         /// <inheritdoc />
                                         public string Name { get; set; } = string.Empty;
                                     }

                                     /// <summary>The shared interface of a feature.</summary>
                                     public interface IFeature
                                     {
                                         /// <summary>The unique identifier of the feature.</summary>
                                         int Id { get; set; }

                                         /// <summary>The name of the feature.</summary>
                                         string Name { get; set; }
                                     }

                                     /// <summary>Query object for features.</summary>
                                     public sealed class FeatureQuery : IFeatureQuery
                                     {
                                         /// <inheritdoc />
                                         public int Page { get; set; }

                                         /// <summary>The optional search term.</summary>
                                         public string? Search { get; set; }
                                     }

                                     /// <summary>The shared query interface.</summary>
                                     public interface IFeatureQuery
                                     {
                                         /// <summary>The zero based page number.</summary>
                                         int Page { get; set; }
                                     }

                                     /// <summary>Payload of a feature.</summary>
                                     public sealed class FeatureBody
                                     {
                                         /// <summary>The description of the feature.</summary>
                                         public string Description { get; set; } = string.Empty;
                                     }
                                 }
                                 """;

    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.None, TimeSpan.FromSeconds(1));

    private static readonly Regex FeatureDtoSchemaRegex = new(
        "new XmlCommentSchema\\(\"FeatureDto\"",
        RegexOptions.None,
        TimeSpan.FromSeconds(1));

    private static string Normalize(string text)
    {
        return WhitespaceRegex.Replace(text, " ");
    }

    /// <summary>Runs the generator over an interface with a single endpoint class.</summary>
    private static async Task<(string Endpoint, string Register)> GenerateAsync(string refitInterface)
    {
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureService.cs"] = Header + Types + refitInterface,
            ["FeatureEndpoints.cs"]
                = "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<IFeatureService>] public sealed class FeatureEndpoints : IFeatureServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(sources);

        return (Normalize(generated["IFeatureServiceEndpoints.g.cs"]),
                Normalize(generated["RefitEndpointRegister.g.cs"]));
    }

    /// <summary>A query object is documented by its properties and not by the object itself.</summary>
    [Fact]
    public async Task QueryObjectParameters_AreFlattenedToTheirProperties()
    {
        (string endpoint, _) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "/// <summary>Gets features.</summary>\n" +
            "/// <param name=\"query\">The query object.</param>\n" +
            "[Get(\"/features\")] Task<int> GetAsync([Query] FeatureQuery query); } }");

        Assert.Contains("\"Page\", \"The zero based page number.\"", endpoint, StringComparison.Ordinal);
        Assert.Contains("\"Search\", \"The optional search term.\"", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain("\"query\", \"The query object.\"", endpoint, StringComparison.Ordinal);
    }

    /// <summary>A cancellation token is documented as the parameter itself and never flattened.</summary>
    [Fact]
    public async Task CancellationTokenParameter_IsNotFlattened()
    {
        (string endpoint, _) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "/// <summary>Gets a feature.</summary>\n" +
            "/// <param name=\"cancellationToken\">The token to monitor for cancellation requests.</param>\n" +
            "[Get(\"/features\")] Task<int> GetAsync(CancellationToken cancellationToken); } }");

        Assert.Contains(
            "\"cancellationToken\", \"The token to monitor for cancellation requests.\"",
            endpoint,
            StringComparison.Ordinal);
        Assert.DoesNotContain("IsCancellationRequested", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain("CanBeCanceled", endpoint, StringComparison.Ordinal);
    }

    /// <summary>A body parameter is documented as the parameter itself, its properties go to the schema.</summary>
    [Fact]
    public async Task BodyParameter_IsNotFlattened()
    {
        (string endpoint, _) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "/// <summary>Creates a feature.</summary>\n" +
            "/// <param name=\"featureBody\">The feature to create.</param>\n" +
            "[Post(\"/features\")] Task<int> CreateAsync([Body] FeatureBody featureBody); } }");

        Assert.Contains("\"featureBody\", \"The feature to create.\"", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "\"Description\", \"The description of the feature.\"",
            endpoint,
            StringComparison.Ordinal);
    }

    /// <summary>
    ///     A returned object registers its own documentation and the documentation of its properties, including the
    ///     properties implemented with &lt;inheritdoc /&gt;.
    /// </summary>
    [Fact]
    public async Task ReturnedObject_RegistersDocumentedPropertiesOfInterfaces()
    {
        (_, string register) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "/// <summary>Gets a feature.</summary>\n" +
            "[Get(\"/features\")] Task<FeatureDto> GetAsync(); } }");

        Assert.Contains("new XmlCommentSchema(\"FeatureDto\", \"A feature.\"", register, StringComparison.Ordinal);
        Assert.Contains(
            "new XmlCommentProperty(\"Id\", \"The unique identifier of the feature.\")",
            register,
            StringComparison.Ordinal);
        Assert.Contains(
            "new XmlCommentProperty(\"Name\", \"The name of the feature.\")",
            register,
            StringComparison.Ordinal);
    }

    /// <summary>Only the objects of a body or a query are registered, route parameters never are.</summary>
    [Fact]
    public async Task RouteOnlyEndpoints_RegisterNoSchema()
    {
        (_, string register) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "/// <summary>Gets a feature.</summary>\n" +
            "[Get(\"/features/{id}\")] Task<int> GetAsync(int id, [Query] string? search); } }");

        Assert.DoesNotContain("IXmlCommentSchemaSource", register, StringComparison.Ordinal);
    }

    /// <summary>Framework types are inlined by OpenAPI and never registered as their own schema.</summary>
    [Fact]
    public async Task FrameworkTypes_AreNotRegistered()
    {
        (_, string register) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "/// <summary>Gets a feature.</summary>\n" +
            "[Get(\"/features\")] Task<FeatureDto> GetAsync([Query] FeatureQuery query); } }");

        Assert.DoesNotContain("new XmlCommentSchema(\"Int32\"", register, StringComparison.Ordinal);
        Assert.DoesNotContain("new XmlCommentSchema(\"String\"", register, StringComparison.Ordinal);
        Assert.DoesNotContain("new XmlCommentSchema(\"NullableOfInt32\"", register, StringComparison.Ordinal);
        Assert.DoesNotContain("new XmlCommentSchema(\"StreamPart\"", register, StringComparison.Ordinal);
    }

    /// <summary>A generic object registers once, with the schema id OpenAPI uses for generic types.</summary>
    [Fact]
    public async Task GenericObject_RegistersOnceWithItsTypeArgument()
    {
        (_, string register) = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "[Get(\"/features\")] Task<FeaturePage> GetAsync(); } }" +
            "\nnamespace TestNs { /// <summary>A page of items.</summary>\n" +
            "public sealed class FeaturePage\n{\n/// <summary>The items of the page.</summary>\npublic List<FeatureDto>? Items { get; set; }\n} }");

        Assert.Contains("new XmlCommentSchema(\"FeaturePage\"", register, StringComparison.Ordinal);
        Assert.Contains(
            "new XmlCommentProperty(\"Items\", \"The items of the page.\")",
            register,
            StringComparison.Ordinal);
        Assert.Contains("new XmlCommentSchema(\"FeatureDto\"", register, StringComparison.Ordinal);
        Assert.Single(FeatureDtoSchemaRegex.Matches(register));
    }
}
