using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>Verifies the source generator produces output and matches expected golden files.</summary>
public class SourceGeneratorTests
{
    private static readonly Regex CrlfRegex = new("\r?\n", RegexOptions.None, TimeSpan.FromSeconds(1));

    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.None, TimeSpan.FromSeconds(1));

    /// <summary>Verifies that running the generator over TestData input produces generated trees.</summary>
    [Fact]
    public async Task Generator_ProducesOutput()
    {
        // Read input sources from files
        Dictionary<string, string> inputSources = await GeneratorTestHelper.ReadSourcesFromDirectoryAsync(
            Path.Combine(AppContext.BaseDirectory, "TestData", "Input"));

        // Create a simple compilation and run the generator directly
        CSharpParseOptions parseOptions = new(LanguageVersion.Preview);
        SyntaxTree[] trees = inputSources.Select(s => CSharpSyntaxTree.ParseText(s.Value, parseOptions)).ToArray();

        List<MetadataReference> references = GeneratorTestHelper.BuildReferences();

        CSharpCompilation compilation = CSharpCompilation.Create(
            "TestAssembly",
            trees,
            references,
            new(OutputKind.DynamicallyLinkedLibrary));

        ISourceGenerator generator = new EndpointGenerator().AsSourceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create([generator], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);

        // Verify generator produced trees
        ImmutableArray<SyntaxTree> generatedTrees = driver.GetRunResult().GeneratedTrees;
        Assert.NotEmpty(generatedTrees);
    }

    /// <summary>Walks up from <paramref name="start" /> to the directory holding the golden files.</summary>
    private static string? FindSourceExpectedDir(string start)
    {
        for (DirectoryInfo? dir = new(start); dir is not null; dir = dir.Parent)
        {
            string expected = Path.Combine(dir.FullName, "TestData", "Expected");
            if (Directory.Exists(expected) && Directory.GetFiles(dir.FullName, "*.csproj").Length > 0)
            {
                return expected;
            }
        }

        return null;
    }

    /// <summary>Verifies that the generator output matches the expected golden files.</summary>
    [Fact]
    public async Task TestData_ProducesExpectedOutput()
    {
        // Read input sources from files instead of string literals
        Dictionary<string, string> inputSources = await GeneratorTestHelper.ReadSourcesFromDirectoryAsync(
            Path.Combine(AppContext.BaseDirectory, "TestData", "Input"));

        // Create a simple compilation and run the generator directly
        CSharpParseOptions parseOptions = new(LanguageVersion.Preview);
        SyntaxTree[] trees = inputSources.Select(s => CSharpSyntaxTree.ParseText(s.Value, parseOptions)).ToArray();

        List<MetadataReference> references = GeneratorTestHelper.BuildReferences();

        CSharpCompilation compilation = CSharpCompilation.Create(
            "TestAssembly",
            trees,
            references,
            new(OutputKind.DynamicallyLinkedLibrary));

        ISourceGenerator generator = new EndpointGenerator().AsSourceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create([generator], parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);

        // Get generated trees and write them to expected directory for inspection
        Dictionary<string, string> actualSources = new(StringComparer.Ordinal);
        foreach (SyntaxTree tree in driver.GetRunResult().GeneratedTrees)
        {
            string fileName = Path.GetFileName(tree.FilePath);
            if (!string.IsNullOrEmpty(fileName))
            {
                SourceText sourceText = await tree.GetTextAsync(CancellationToken.None);
                actualSources[fileName] = sourceText.ToString();
            }
        }

        // Read expected generated sources from files
        string expectedDir = Path.Combine(AppContext.BaseDirectory, "TestData", "Expected");
        Assert.True(Directory.Exists(expectedDir), "Expected directory must exist for comparison test.");

        Dictionary<string, string> expectedSources = new(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(expectedDir, "*.cs"))
        {
            expectedSources[Path.GetFileName(file)] = await File.ReadAllTextAsync(file);
        }

        // Run the tests with UPDATE_EXPECTED=1 to refresh the golden files from the current generator output.
        if (string.Equals(Environment.GetEnvironmentVariable("UPDATE_EXPECTED"), "1", StringComparison.Ordinal))
        {
            string sourceExpectedDir = FindSourceExpectedDir(AppContext.BaseDirectory)!;
            foreach (KeyValuePair<string, string> actual in actualSources)
            {
                string text = CrlfRegex.Replace(actual.Value, "\r\n");
                await File.WriteAllTextAsync(Path.Combine(sourceExpectedDir, actual.Key), text);
                await File.WriteAllTextAsync(Path.Combine(expectedDir, actual.Key), text);
            }

            return; // The golden files got refreshed, the next run compares against them.
        }

        Assert.NotEmpty(expectedSources);
        // Compare each generated source against expected
        foreach (KeyValuePair<string, string> kvp in actualSources)
        {
            if (expectedSources.TryGetValue(kvp.Key, out string? expected))
            {
                // Normalize line endings before comparing (CRLF vs LF) and ignore whitespace differences
                string normalizedActual = WhitespaceRegex.Replace(kvp.Value.Replace("\r\n", "\n"), " ");
                string normalizedExpected = WhitespaceRegex.Replace(expected.Replace("\r\n", "\n"), " ");
                Assert.Equal(normalizedExpected, normalizedActual);
            }
            else
            {
                Assert.Fail($"Expected file '{kvp.Key}' not found.");
            }
        }
    }
}
