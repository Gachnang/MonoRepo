using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Tests for the diagnostics reported by the endpoint generator (GA007000/GA007001/GA007002), exercised through the shared
///     <see cref="GeneratorTestHelper.RunGeneratorAsync" /> harness so each error/warning path is verified independently
///     of golden-file output.
/// </summary>
public class DiagnosticTests
{
    private const string Header = "using System.Collections.Generic;\n" +
                                  "using System.Threading.Tasks;\n" +
                                  "using Refit;\n" +
                                  "using Gachnang.Core.Api;\n\n";

    /// <summary>Builds an EndpointForRefit class + interface pair and returns the reported diagnostics.</summary>
    private static async Task<ImmutableArray<Diagnostic>> GenerateAsync(string endpointClass)
    {
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureService { [Get(\"/items\")] Task<int> GetItem(); } }",
            ["FeatureEndpoints.cs"] = "using Gachnang.Core.Api;\nnamespace TestNs {\n" + endpointClass + "\n}",
        };

        (_, ImmutableArray<Diagnostic> diagnostics) = await GeneratorTestHelper.RunGeneratorAsync(sources);
        return diagnostics;
    }

    /// <summary>WrongAccessibility_ReportsGA007001</summary>
    [Fact]
    public async Task WrongAccessibility_ReportsGA007001()
    {
        ImmutableArray<Diagnostic> diagnostics = await GenerateAsync(
            "[EndpointForRefit<IFeatureService>] private class FeatureEndpoints : IFeatureServiceEndpoints {}");

        Diagnostic? ga007001 = null;
        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (string.Equals(diagnostic.Id, "GA007001", StringComparison.Ordinal))
            {
                ga007001 = diagnostic;
                break;
            }
        }

        Assert.True(ga007001 is not null);
        if (ga007001 is not null)
        {
            Assert.Equal(DiagnosticSeverity.Error, ga007001.Severity);
        }
    }

    /// <summary>WrongInheritance_ReportsGA007002Warning</summary>
    [Fact]
    public async Task WrongInheritance_ReportsGA007002Warning()
    {
        ImmutableArray<Diagnostic> diagnostics = await GenerateAsync(
            "[EndpointForRefit<IFeatureService>] internal class FeatureEndpoints {}");

        Diagnostic? ga007002 = null;
        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (string.Equals(diagnostic.Id, "GA007002", StringComparison.Ordinal))
            {
                ga007002 = diagnostic;
                break;
            }
        }

        Assert.True(ga007002 is not null);
        if (ga007002 is not null)
        {
            Assert.Equal(DiagnosticSeverity.Warning, ga007002.Severity);
        }
    }

    /// <summary>MalformedDocComment_IsSkippedWithoutDiagnostic</summary>
    [Fact]
    public async Task MalformedDocComment_IsSkippedWithoutDiagnostic()
    {
        // A malformed XML documentation comment is skipped like a malformed AdditionalFile: the endpoint is still
        // generated and no diagnostic is reported, so one broken comment never aborts generation.
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureService {" +
                "\n/// <summary><unclosed\n[Get(\"/items\")] Task<int> GetItem(); } }",
            ["FeatureEndpoints.cs"] = "using Gachnang.Core.Api;\nnamespace TestNs { " +
                                      "[EndpointForRefit<IFeatureService>] internal class FeatureEndpoints : IFeatureServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, ImmutableArray<Diagnostic> diagnostics) =
            await GeneratorTestHelper.RunGeneratorAsync(sources);

        Assert.Empty(diagnostics);
        Assert.Contains("IFeatureServiceEndpoints.g.cs", generated.Keys, StringComparer.Ordinal);
    }

    /// <summary>DuplicateProducesProblem_ReportsGA007003Warning</summary>
    [Fact]
    public async Task DuplicateProducesProblem_ReportsGA007003Warning()
    {
        // Two identical produces status codes on one method must not crash generation; the duplicate is kept once.
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureService {" +
                "[Get(\"/items/{id}\")] [ProducesProblem(404)] [ProducesProblem(404)] Task<int> GetItem(int id); } }",
            ["FeatureEndpoints.cs"] = "using Gachnang.Core.Api;\nnamespace TestNs { " +
                                      "[EndpointForRefit<IFeatureService>] internal class FeatureEndpoints : IFeatureServiceEndpoints {} }",
        };

        (_, ImmutableArray<Diagnostic> diagnostics) = await GeneratorTestHelper.RunGeneratorAsync(sources);

        // A warning is reported and generation still succeeds.
        Diagnostic? ga007003 = null;
        foreach (Diagnostic diagnostic in diagnostics)
        {
            if (string.Equals(diagnostic.Id, "GA007003", StringComparison.Ordinal))
            {
                ga007003 = diagnostic;
                break;
            }
        }

        Assert.True(ga007003 is not null);
        if (ga007003 is not null)
        {
            Assert.Equal(DiagnosticSeverity.Warning, ga007003.Severity);
        }
    }

    /// <summary>DuplicateProducesValidationProblem_DoesNotCrashAndDeduplicates</summary>
    [Fact]
    public async Task DuplicateProducesValidationProblem_DoesNotCrashAndDeduplicates()
    {
        Dictionary<string, string> sources = new(StringComparer.Ordinal)
        {
            ["IFeatureService.cs"] =
                Header +
                "namespace TestNs { public interface IFeatureService {" +
                "[Post(\"/items/{id}\")] [ProducesValidationProblem] [ProducesValidationProblem] Task<int> Add(int id); } }",
            ["FeatureEndpoints.cs"] = "using Gachnang.Core.Api;\nnamespace TestNs { " +
                                      "[EndpointForRefit<IFeatureService>] internal class FeatureEndpoints : IFeatureServiceEndpoints {} }",
        };

        (Dictionary<string, string> generated, _) = await GeneratorTestHelper.RunGeneratorAsync(sources);

        // Both attributes map to the same default 400 status; output must contain a single ProducesValidationProblem call.
        Assert.Contains("IFeatureServiceEndpoints.g.cs", generated.Keys);
        string output = generated["IFeatureServiceEndpoints.g.cs"].Replace("\r\n", "\n");
        int count = 0;
        foreach (string line in output.Split('\n'))
        {
            if (line.Contains(".ProducesValidationProblem(400)"))
            {
                count++;
            }
        }

        Assert.Equal(1, count);
    }
}