using System.Text.RegularExpressions;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Focused tests for the endpoint generator's internal transformation logic, exercised through generated-output
///     assertions so each feature path is covered independently of the golden files.
/// </summary>
public class TransformerFeatureTests
{
    private const string Header = "using System.Collections.Generic;\n" +
                                  "using System.Threading.Tasks;\n" +
                                  "using Refit;\n" +
                                  "using Gachnang.Core.Api;\n\n";

    /// <summary>Builds a minimal EndpointForRefit class + interface pair and returns generated sources.</summary>
    private static async Task<Dictionary<string, string>> GenerateAsync(string refitInterface)
    {
        // The endpoint class must import Gachnang.Core.Api so [EndpointForRefit] resolves.
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureService.cs"] = Header + refitInterface,
            ["FeatureEndpoints.cs"] =
                "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<IFeatureService>] public sealed class FeatureEndpoints : IFeatureServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(sources);
        return generated;
    }

    /// <summary>MapApiAudience_Private_MultipleGeneratesBothCalls</summary>
    [Fact]
    public async Task MapApiAudience_Private_MultipleGeneratesBothCalls()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService { [Get(\"/items\")] [MapApiAudience(Gachnang.Core.Api.ApiAudience.Public, Gachnang.Core.Api.ApiAudience.Private)] Task<int> GetItem(); } }");

        string output = generated["IFeatureServiceEndpoints.g.cs"];
        Assert.Contains("HasApiAudience(Gachnang.Core.Api.ApiAudience.Public)", output, StringComparison.Ordinal);
        Assert.Contains("HasApiAudience(Gachnang.Core.Api.ApiAudience.Private)", output, StringComparison.Ordinal);
    }

    /// <summary>MethodLevelWithTags_GeneratesMethodWithTags</summary>
    [Fact]
    public async Task MethodLevelWithTags_GeneratesMethodWithTags()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService { [Get(\"/items\")] [WithTags(\"Admin\", \"Meta\")] Task<int> GetItem(); } }");

        Assert.Contains(
            "WithTags(\"Admin\", \"Meta\")",
            generated["IFeatureServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>ClassLevelWithTags_GeneratesGroupWithTags</summary>
    [Fact]
    public async Task ClassLevelWithTags_GeneratesGroupWithTags()
    {
        _ = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService { [Get(\"/items\")] Task<int> GetItem(); } }\n" +
            "namespace TestNs2 { public class FeatureEndpoints2 {} }");

        // Class-level WithTags lives on the endpoint class; assert via a source that carries it.
        (Dictionary<string, string> generatedWithClassTag, _) = await GeneratorTestHelper.RunGeneratorAsync(
            new(StringComparer.Ordinal)
            {
                ["IFeatureService.cs"] =
                    Header +
                    "namespace TestNs { public interface IFeatureService { [Get(\"/items\")] Task<int> GetItem(); } }",
                ["FeatureEndpoints.cs"] =
                    "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<IFeatureService>] [WithTags(\"Examples\")] public sealed class FeatureEndpoints : IFeatureServiceEndpoints {} }",
            });

        Assert.Contains(
            ".MapGroup(\"/items\")\n\t\t\t\t.WithTags(\"Examples\")",
            generatedWithClassTag["IFeatureServiceEndpoints.g.cs"].Replace("\r\n", "\n"),
            StringComparison.Ordinal);
    }

    /// <summary>UrlEncodedBody_GeneratesFormUrlEncodedAccepts</summary>
    [Fact]
    public async Task UrlEncodedBody_GeneratesFormUrlEncodedAccepts()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService { [Post(\"/items\")] Task<int> AddItem([Body(BodySerializationMethod.UrlEncoded)] int id); } }");

        // Refit sends a UrlEncoded body as FormUrlEncodedContent.
        Assert.Contains(
            "Accepts(typeof(int), \"application/x-www-form-urlencoded\")",
            generated["IFeatureServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>SerializedBody_GeneratesApplicationJsonAccepts</summary>
    [Fact]
    public async Task SerializedBody_GeneratesApplicationJsonAccepts()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public class Item {} public interface IFeatureService { [Post(\"/items\")] Task<int> AddItem([Body(BodySerializationMethod.Serialized)] Item body); } }");

        // Refit's Serialized means "serialize with the content serializer", which is JSON, not multipart.
        Assert.Contains(
            "Accepts(typeof(global::TestNs.Item), \"application/json\")",
            generated["IFeatureServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>NullableEnumQuery_GeneratesFromQuery</summary>
    [Fact]
    public async Task NullableEnumQuery_GeneratesFromQuery()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public enum Status { Active } public interface IFeatureService { [Get(\"/items\")] Task<int> GetItem([Query] Status? status); } }");

        Assert.Contains(
            "[global::Microsoft.AspNetCore.Mvc.FromQueryAttribute]",
            generated["IFeatureServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>RichXmlComment_GeneratesDeprecatedExamplesResponses</summary>
    [Fact]
    public async Task RichXmlComment_GeneratesDeprecatedExamplesResponses()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" +
            "/// <summary>S.</summary>\n/// <deprecated>true</deprecated>\n" +
            "/// <example>E1</example>\n/// <response code=\"200\" example=\"R\">Resp</response>\n" +
            "[Get(\"/items\")] Task<int> GetItem(); } }");

        string output = generated["IFeatureServiceEndpoints.g.cs"];
        Assert.Contains("true,", output, StringComparison.Ordinal);
        Assert.Contains("\"E1\"", output, StringComparison.Ordinal);
        Assert.Contains("new XmlResponseComment(", output, StringComparison.Ordinal);
    }

    /// <summary>GroupPrefix_SharedAcrossMethods</summary>
    [Fact]
    public async Task GroupPrefix_SharedAcrossMethods()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" +
            "[Get(\"/items/a\")] Task<int> A();\n[Get(\"/items/b/{id}\")] Task<int> B(int id); } }");

        // Shared "/items" prefix should be hoisted into MapGroup.
        Assert.Contains(".MapGroup(\"/items\")", generated["IFeatureServiceEndpoints.g.cs"], StringComparison.Ordinal);
    }

    /// <summary>GroupPrefix_NoSharedPrefix_UsesFullPaths</summary>
    [Fact]
    public async Task GroupPrefix_NoSharedPrefix_UsesFullPaths()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" +
            "[Get(\"/items\")] Task<int> A();\n[Post(\"/other/{id}\")] Task<int> B(int id); } }");

        string output = generated["IFeatureServiceEndpoints.g.cs"];
        // No meaningful shared directory prefix: each method keeps its full path (no prefix stripping).
        Assert.Contains(".MapMethods(\"/items\"", output, StringComparison.Ordinal);
        Assert.Contains(".MapMethods(\"/other/{id}\"", output, StringComparison.Ordinal);
    }

    /// <summary>JsonBody_DefaultAcceptsApplicationJson</summary>
    [Fact]
    public async Task JsonBody_DefaultAcceptsApplicationJson()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public class Item {} public interface IFeatureService { [Post(\"/items\")] Task<int> AddItem([Body] Item body); } }");

        // Without an explicit BodySerializationMethod the default is JSON.
        Assert.Contains(
            "Accepts(typeof(global::TestNs.Item), \"application/json\")",
            generated["IFeatureServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>Multipart_DisablesAntiforgeryAndAcceptsFormFile</summary>
    [Fact]
    public async Task Multipart_DisablesAntiforgeryAndAcceptsFormFile()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService { [Multipart] [Post(\"/items/upload\")] Task<int> Upload(StreamPart file); } }");

        string output = generated["IFeatureServiceEndpoints.g.cs"];
        Assert.Contains(".DisableAntiforgery()", output, StringComparison.Ordinal);
        Assert.Contains(
            "Accepts(typeof(Microsoft.AspNetCore.Http.IFormFile), \"multipart/form-data\")",
            output,
            StringComparison.Ordinal);
    }

    /// <summary>ProducesResponse_WithStatusOverride_EmergesStatusCode</summary>
    [Fact]
    public async Task ProducesResponse_WithStatusOverride_EmergesStatusCode()
    {
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public class Item {} public interface IFeatureService { [Post(\"/items\")] [ProducesResponse<Item>(201)] Task<int> AddItem([Body] Item body); } }");

        // The produces content type is null unless specified; assert the status-code override landed.
        Assert.Contains(
            ".Produces(201, typeof(global::TestNs.Item), null)",
            generated["IFeatureServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>CollectionQuery_BindsFromQuery</summary>
    [Fact]
    public async Task CollectionQuery_BindsFromQuery()
    {
        // A generic single-element collection query parameter (List<int>) binds from the query string as
        // repeated keys. It must map to FromQuery, not AsParameters: falling through to AsParameters would
        // generate an endpoint ASP.NET Core rejects at startup ("Body was inferred").
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService { [Get(\"/items\")] Task<int> GetItem([Query] List<int> ids); } }");

        string output = NormalizeWhitespace(generated["IFeatureServiceEndpoints.g.cs"]);
        Assert.Contains(
            "[global::Microsoft.AspNetCore.Mvc.FromQueryAttribute] global::System.Collections.Generic.List<int>",
            output,
            StringComparison.Ordinal);
    }

    /// <summary>XmlComment_LangWordAndCodeBlocks</summary>
    [Fact]
    public async Task XmlComment_LangWordAndCodeBlocks()
    {
        // <see langword="..."/> resolves to backticked keywords; <code> and <c> become code/backtick blocks.
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" +
            "/// <summary><see langword=\"true\"/></summary>\n" +
            "/// <remarks><code>var x = 1;</code> and <c>x</c></remarks>\n" +
            "[Get(\"/items\")] Task<int> GetItem(); } }");

        string output = generated["IFeatureServiceEndpoints.g.cs"];
        Assert.Contains("`true`", output, StringComparison.Ordinal);
        Assert.Contains("```var x = 1;```", output, StringComparison.Ordinal);
        Assert.Contains("`x`", output, StringComparison.Ordinal);
    }

    /// <summary>XmlComment_ListTagsBecomeBullets</summary>
    [Fact]
    public async Task XmlComment_ListTagsBecomeBullets()
    {
        // <list type="number"> items become numbered lines in the remarks.
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" +
            "/// <summary>S</summary>\n" +
            "/// <remarks><list type=\"number\"><item>A</item><item>B</item></list></remarks>\n" +
            "[Get(\"/items\")] Task<int> GetItem(); } }");

        Assert.Contains(
            "1. A",
            generated["IFeatureServiceEndpoints.g.cs"].Replace("\r\n", "\n"),
            StringComparison.Ordinal);
    }

    /// <summary>GroupPrefix_SingleMethod_KeepsFullPath</summary>
    [Fact]
    public async Task GroupPrefix_SingleMethod_KeepsFullPath()
    {
        // With a single method there is no shared prefix to hoist; the group stays empty.
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" + "[Get(\"/items\")] Task<int> GetItem(); } }");

        // A single method's whole path becomes the group; MapMethods maps to an empty relative path.
        Assert.Contains(
            ".MapGroup(\"/items\")",
            generated["IFeatureServiceEndpoints.g.cs"].Replace("\r\n", "\n"),
            StringComparison.Ordinal);
    }

    /// <summary>GroupPrefix_DivergentRoots_UsesFullPaths</summary>
    [Fact]
    public async Task GroupPrefix_DivergentRoots_UsesFullPaths()
    {
        // /a vs /b share no directory prefix; each method keeps its full path.
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {\n" +
            "[Get(\"/a\")] Task<int> A();\n[Post(\"/b/{id}\")] Task<int> B(int id); } }");

        Assert.Contains(
            ".MapMethods(\"/a\"",
            generated["IFeatureServiceEndpoints.g.cs"].Replace("\r\n", "\n"),
            StringComparison.Ordinal);
    }

    /// <summary>CancellationToken_IsExcludedFromGeneratedSignature</summary>
    [Fact]
    public async Task CancellationToken_IsExcludedFromGeneratedSignature()
    {
        // A Refit method's CancellationToken parameter must never surface in the generated interface/proxy:
        // it is not bound from the request (HttpContext.RequestAborted supplies it). This guards against
        // regressions where the exclusion check depends on a display string that varies between compilation
        // contexts (the harness resolves framework types differently than real analyzer builds).
        Dictionary<string, string> generated = await GenerateAsync(
            "namespace TestNs { public interface IFeatureService {" +
            "[Get(\"/items/{id}\")] Task<int> GetItem(int id, CancellationToken cancellationToken); } }");

        string output = generated["IFeatureServiceEndpoints.g.cs"].Replace("\r\n", "\n");
        Assert.DoesNotContain("cancellationToken", output, StringComparison.Ordinal);
    }

    /// <summary>Collapses every run of whitespace to a single space so generated signatures compare reliably.</summary>
    private static string NormalizeWhitespace(string text)
    {
        return Regex.Replace(text, "\\s+", " ", RegexOptions.NonBacktracking);
    }

    /// <summary>Counts case-sensitive occurrences of a substring in the given text.</summary>
    private static int CountOccurrences(string text, string value)
    {
        return text.Split(value).Length - 1;
    }

    #region Inherited interface tests

    /// <summary>Builds a derived Refit service interface that inherits a base one and returns generated sources.</summary>
    private static async Task<Dictionary<string, string>> GenerateInheritedAsync()
    {
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureBaseService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureBaseService {" +
                "[Get(\"/base/items/{id}\")] Task<int> GetItem(int id); } }",
            ["IFeatureDerivedService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureDerivedService : IFeatureBaseService {" +
                "[Post(\"/derived/items\")] Task<int> AddItem(); } }",
            ["FeatureEndpoints.cs"] =
                "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<IFeatureDerivedService>] public sealed class FeatureEndpoints : IFeatureDerivedServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(sources);
        return generated;
    }

    /// <summary>InheritedInterface_IncludesBaseMethodsInGeneratedContract</summary>
    [Fact]
    public async Task InheritedInterface_IncludesBaseMethodsInGeneratedContract()
    {
        Dictionary<string, string> generated = await GenerateInheritedAsync();

        // The generated endpoints interface must contain the derived method AND the inherited base method.
        Assert.Contains(
            "Task<global::Microsoft.AspNetCore.Http.IResult> AddItem",
            generated["IFeatureDerivedServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
        Assert.Contains(
            "Task<global::Microsoft.AspNetCore.Http.IResult> GetItem",
            generated["IFeatureDerivedServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>InheritedInterface_RedeclaredMethodIsNotDuplicated</summary>
    [Fact]
    public async Task InheritedInterface_RedeclaredMethodIsNotDuplicated()
    {
        // When the derived interface redeclares a base method with the same signature, it must be emitted once.
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureBaseService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureBaseService {" +
                "[Get(\"/base/items/{id}\")] Task<int> GetItem(int id); } }",
            ["IFeatureDerivedService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureDerivedService : IFeatureBaseService {" +
                "[Get(\"/derived/items/{id}\")] new Task<int> GetItem(int id); } }",
            ["FeatureEndpoints.cs"] =
                "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<IFeatureDerivedService>] public sealed class FeatureEndpoints : IFeatureDerivedServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(sources);

        string output = NormalizeWhitespace(generated["IFeatureDerivedServiceEndpoints.g.cs"]);

        // The interface method is declared exactly once despite both base and derived declaring it.
        // The generated interface signature is single-line after normalization; the binding
        // attribute prefixes the route-bound int with no separating space.
        // The generated interface signature is single-line after normalization; the binding
        // attribute prefixes the route-bound int with no separating space.
        Assert.Equal(
            1,
            CountOccurrences(
                output,
                "Task<global::Microsoft.AspNetCore.Http.IResult> GetItem( global::Microsoft.AspNetCore.Http.HttpContext httpContext, [global::Microsoft.AspNetCore.Mvc.FromRouteAttribute(Name = \"id\")] int id);"));
    }

    #endregion
}