using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Verifies that XML documentation comments for members defined in a referenced assembly (metadata symbols) are
///     resolved from the compiler-generated .xml files passed as AdditionalFiles. This is required because
///     ISymbol.GetDocumentationCommentXml() returns null for metadata symbols during source-generator execution
///     (dotnet/roslyn#23673), so reading those docs inline does not work in real builds.
/// </summary>
public class XmlCommentAdditionalFileTests
{
    private const string Header = "using System.Threading.Tasks;\nusing Refit;\n";

    /// <summary>Builds an auxiliary "contract" assembly containing a Refit interface and returns its metadata reference.</summary>
    private static async Task<MetadataReference> BuildContractAssemblyAsync(
        CancellationToken cancellationToken = default)
    {
        string contractSource = Header +
                                "namespace TestNs.Contract\n{\n" +
                                "public interface IContractService\n{" +
                                "[Get(\"/items/{id}\")] Task<int> GetItem(int id);\n" +
                                "[Post(\"/items\")] Task<System.Guid> Create();\n" +
                                "}\n}";

        CSharpParseOptions parseOptions = new(LanguageVersion.Preview);
        SyntaxTree tree = CSharpSyntaxTree.ParseText(contractSource, parseOptions);

        // Build a managed-only reference set: BuildReferences() includes native/unmanaged DLLs from the shared
        // frameworks which Roslyn cannot read when compiling AND emitting an assembly, so filter to valid metadata.
        List<MetadataReference> references = GeneratorTestHelper.BuildManagedReferences();
        CSharpCompilation contract = CSharpCompilation.Create(
            "ContractAssembly",
            [tree],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));

        cancellationToken.ThrowIfCancellationRequested();
        await using MemoryStream stream = new();
        EmitResult result = contract.Emit(stream);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics.Select(d => d.ToString())));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    /// <summary>Runs the generator over an endpoint class targeting a referenced metadata interface with given doc files.</summary>
    private static async Task<Dictionary<string, string>> GenerateForMetadataInterfaceAsync(
        IReadOnlyDictionary<string, string> additionalFiles,
        CancellationToken cancellationToken = default)
    {
        MetadataReference contractRef = await BuildContractAssemblyAsync(cancellationToken);

        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["FeatureEndpoints.cs"] =
                "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<TestNs.Contract.IContractService>] public sealed class FeatureEndpoints : IContractServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(
            sources,
            additionalFiles,
            [contractRef],
            cancellationToken);
        return generated;
    }

    /// <summary>Metadata-symbol docs are resolved from AdditionalFiles .xml (GetDocumentationCommentXml returns null).</summary>
    [Fact]
    public async Task MetadataInterface_ReadsSummaryFromAdditionalXmlFile()
    {
        // A compiler-generated documentation file for the referenced contract assembly. The member name uses the
        // documented id WITH the return-type suffix ("~Task{...}"), exactly as MSBuild emits it, so this also proves
        // doc-id normalization on the lookup path.
        Dictionary<string, string> additionalFiles = new(StringComparer.Ordinal)
        {
            ["Gachnang.Contract.xml"] = "<doc>\n" +
                                  "  <members>\n" +
                                  "    <member name=\"M:TestNs.Contract.IContractService.GetItem(System.Int32)~System.Threading.Tasks.Task{System.Int32}\">\n" +
                                  "      <summary>Fetches an item by its identifier.</summary>\n" +
                                  "    </member>\n" +
                                  "  </members>\n" +
                                  "</doc>",
        };

        Dictionary<string, string> generated = await GenerateForMetadataInterfaceAsync(additionalFiles);

        // The summary must be emitted even though the method symbol lives in a referenced assembly.
        Assert.Contains(
            "\"Fetches an item by its identifier.\"",
            generated["IContractServiceEndpoints.g.cs"],
            StringComparison.Ordinal);
    }

    /// <summary>Without any matching .xml entry, no XmlComment is emitted for metadata symbols.</summary>
    [Fact]
    public async Task MetadataInterface_NoXmlFile_EmitsNoHasXmlComment()
    {
        // Provide an empty doc file: there is no member entry to resolve.
        Dictionary<string, string> additionalFiles = new(StringComparer.Ordinal)
        {
            ["Gachnang.Contract.xml"] = "<doc><members></members></doc>",
        };

        Dictionary<string, string> generated = await GenerateForMetadataInterfaceAsync(additionalFiles);

        // No comment was found, so the HasXmlComment call must not be emitted for GetItem.
        Assert.DoesNotContain("HasXmlComment", generated["IContractServiceEndpoints.g.cs"], StringComparison.Ordinal);
    }

    /// <summary>Malformed additional doc files are ignored without crashing generation.</summary>
    [Fact]
    public async Task MetadataInterface_MalformedXmlFile_IsIgnored()
    {
        Dictionary<string, string> additionalFiles = new(StringComparer.Ordinal)
        {
            ["Gachnang.Broken.xml"] = "<doc><members><member name=\"M:TestNs.Contract.IContractService.GetItem",
        };

        // Must not throw; malformed files are skipped.
        Dictionary<string, string> generated = await GenerateForMetadataInterfaceAsync(additionalFiles);

        Assert.DoesNotContain("HasXmlComment", generated["IContractServiceEndpoints.g.cs"], StringComparison.Ordinal);
    }

    /// <summary>The richer sections (remarks/returns) are parsed from the AdditionalFiles xml too.</summary>
    [Fact]
    public async Task MetadataInterface_ReadsRichSectionsFromAdditionalXmlFile()
    {
        Dictionary<string, string> additionalFiles = new(StringComparer.Ordinal)
        {
            ["Gachnang.Contract.xml"] = "<doc>\n" +
                                  "  <members>\n" +
                                  "    <member name=\"M:TestNs.Contract.IContractService.Create\">\n" +
                                  "      <summary>Creates a new resource.</summary>\n" +
                                  "      <remarks><code>var id = await service.Create();</code></remarks>\n" +
                                  "      <returns>The created identifier.</returns>\n" +
                                  "    </member>\n" +
                                  "  </members>\n" +
                                  "</doc>",
        };

        Dictionary<string, string> generated = await GenerateForMetadataInterfaceAsync(additionalFiles);

        string output = generated["IContractServiceEndpoints.g.cs"];
        Assert.Contains("\"Creates a new resource.\"", output, StringComparison.Ordinal);
        // <code> becomes a ``` code block in the remarks.
        Assert.Contains(
            "```var id = await service.Create();```",
            output.Replace("\r\n", "\n"),
            StringComparison.Ordinal);
        Assert.Contains("\"The created identifier.\"", output, StringComparison.Ordinal);
    }

    /// <summary>An interface defined in source still resolves its docs inline (no regression).</summary>
    [Fact]
    public async Task SourceInterface_InlineDocsStillWork()
    {
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["ISourceService.cs"] =
                Header +
                "namespace TestNs { public interface ISourceService {\n" +
                "/// <summary>In-source docs.</summary>\n" +
                "[Get(\"/items\")] Task<int> GetItem(); } }",
            ["FeatureEndpoints.cs"] =
                "using Gachnang.Core.Api;\nnamespace TestNs { [EndpointForRefit<ISourceService>] public sealed class FeatureEndpoints : ISourceServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(sources);

        Assert.Contains("\"In-source docs.\"", generated["ISourceServiceEndpoints.g.cs"], StringComparison.Ordinal);
    }
}