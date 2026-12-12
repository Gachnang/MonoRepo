using System.Collections.Immutable;
using System.Reflection;
using System.Runtime;
using Microsoft.AspNetCore.Http;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Refit;

namespace Gachnang.Core.Api.EndpointGeneration;

internal static class GeneratorTestHelper
{
    /// <summary>
    ///     Builds metadata references robustly: all already-loaded process assemblies, every DLL in the test output
    ///     directory (Refit / Gachnang.Core.Api), plus the Microsoft.NETCore.App and Microsoft.AspNetCore.App shared-framework
    ///     directories so framework types are always resolvable.
    /// </summary>
    public static List<MetadataReference> BuildReferences()
    {
        // Force-load ASP.NET Core assemblies into the process so their shared-framework directory is discoverable.
        _ = typeof(IResult).Assembly;
        _ = typeof(GCSettings);

        string coreDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        string aspnetDir = Path.GetDirectoryName(typeof(IResult).Assembly.Location)!;

        List<string> dirs = new() { AppContext.BaseDirectory, coreDir, aspnetDir };

        List<MetadataReference> references = new();
        foreach (string file in dirs
                     .SelectMany(dir =>
                         Directory.Exists(dir) ? Directory.GetFiles(dir, "*.dll") : Array.Empty<string>())
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            // Skip native / non-managed DLLs that Roslyn cannot read as metadata.
            try
            {
                references.Add(MetadataReference.CreateFromFile(file));
            }
            catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException)
            {
                // continue;
            }
        }

        return references;
    }

    /// <summary>
    ///     Builds a managed-only reference set (framework + Refit + Gachnang) for compiling an auxiliary assembly. Unlike
    ///     <see cref="BuildReferences" /> it validates each candidate is actually a managed .NET assembly, so native/unmanaged
    ///     shared-framework DLLs never break an Emit.
    /// </summary>
    public static List<MetadataReference> BuildManagedReferences()
    {
        string coreDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        string aspnetDir = Path.GetDirectoryName(typeof(GetAttribute).Assembly.Location)!;

        IEnumerable<string> files = Directory
            .GetFiles(AppContext.BaseDirectory, "*.dll")
            .Concat(Directory.GetFiles(coreDir, "*.dll"))
            .Concat(Directory.GetFiles(aspnetDir, "*.dll"))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        List<MetadataReference> references = new();
        foreach (string file in files)
        {
            // AssemblyName.GetAssemblyName throws for native/unmanaged PE images; keep only managed assemblies.
            try
            {
                _ = AssemblyName.GetAssemblyName(file);
                references.Add(MetadataReference.CreateFromFile(file));
            }
            catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException)
            {
                // skip unreadable / non-managed files
            }
        }

        return references;
    }

    /// <summary>
    ///     Runs the endpoint generator over the given sources using references resolved from the test output. Returns a
    ///     tuple of generated source files (name -> content) plus any diagnostics reported by the generator on the output
    ///     compilation.
    /// </summary>
    /// <param name="sources">Source file names mapped to their contents.</param>
    /// <param name="additionalFiles">
    ///     Optional AdditionalFile paths (e.g. compiler-generated .xml doc files) fed into the
    ///     generator's AdditionalTextsProvider, simulating how MSBuild passes them as &lt;AdditionalFiles&gt;.
    /// </param>
    /// <param name="extraReferences">
    ///     Optional metadata references prepended to the resolved set so tests can reference an
    ///     auxiliary assembly (e.g. a contract interface defined in a separate compilation).
    /// </param>
    /// <param name="cancellationToken">The cancellation token to monitor for cancellation requests.</param>
    public static async Task<(Dictionary<string, string> Sources, ImmutableArray<Diagnostic> Diagnostics)>
        RunGeneratorAsync(
            Dictionary<string, string> sources,
            IReadOnlyDictionary<string, string>? additionalFiles = null,
            IEnumerable<MetadataReference>? extraReferences = null,
            CancellationToken cancellationToken = default)
    {
        CSharpParseOptions parseOptions = new(LanguageVersion.Preview);

        List<MetadataReference> references = BuildReferences();
        if (extraReferences is not null)
        {
            // Insert first so the auxiliary assembly takes precedence over framework copies of its types.
            references.InsertRange(0, extraReferences);
        }

        SyntaxTree[] trees = sources
            .Select(s => CSharpSyntaxTree.ParseText(s.Value, parseOptions, cancellationToken: cancellationToken))
            .ToArray();
        CSharpCompilation compilation = CSharpCompilation.Create(
            "TestAssembly",
            trees,
            references,
            new(OutputKind.DynamicallyLinkedLibrary));

        ISourceGenerator generator = new EndpointGenerator().AsSourceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create([generator], parseOptions: parseOptions);
        if (additionalFiles is { Count: > 0 })
        {
            ImmutableArray<AdditionalText> texts = additionalFiles
                .Select(kvp => (AdditionalText)new InMemoryAdditionalText(kvp.Key, SourceText.From(kvp.Value)))
                .ToImmutableArray();
            driver = driver.AddAdditionalTexts(texts);
        }

        // CSharpGeneratorDriver is immutable; RunGeneratorsAndUpdateCompilation returns a NEW driver carrying the run results.
        // CA2016: forward the caller's CancellationToken into generation and text retrieval below.
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _, cancellationToken);

        Dictionary<string, string> generatedSources = new(StringComparer.Ordinal);
        foreach (SyntaxTree tree in driver.GetRunResult().GeneratedTrees)
        {
            string fileName = Path.GetFileName(tree.FilePath);
            if (!string.IsNullOrEmpty(fileName))
            {
                SourceText sourceText = await tree.GetTextAsync(cancellationToken);
                generatedSources[fileName] = sourceText.ToString();
            }
        }

        // Generator-reported diagnostics (e.g. GA007001/GA007002) surface on the driver run result, not the whole compilation.
        ImmutableArray<Diagnostic> generatorDiagnostics = driver
            .GetRunResult()
            .Diagnostics.Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .ToImmutableArray();

        return (generatedSources, generatorDiagnostics);
    }

    /// <summary>Reads all .cs files from the specified directory and returns them as a dictionary.</summary>
    public static async Task<Dictionary<string, string>> ReadSourcesFromDirectoryAsync(
        string directoryPath,
        CancellationToken cancellationToken = default)
    {
        Dictionary<string, string> sources = new(StringComparer.Ordinal);

        foreach (string file in Directory.GetFiles(directoryPath, "*.cs"))
        {
            string fileName = Path.GetFileName(file);
            sources[fileName] = await File.ReadAllTextAsync(file, cancellationToken);
        }

        return sources;
    }

    /// <summary>In-memory AdditionalText used to feed compiler-generated .xml doc files into the generator.</summary>
    private sealed class InMemoryAdditionalText : AdditionalText
    {
        private readonly SourceText _text;

        public InMemoryAdditionalText(string path, SourceText text)
        {
            Path = path;
            _text = text;
        }

        public override string Path { get; }

        public override SourceText GetText(CancellationToken cancellationToken = default)
        {
            return _text;
        }
    }
}
