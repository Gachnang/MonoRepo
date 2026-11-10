using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Gachnang.Core.Analyzers;
using Gachnang.Core.Analyzers.Rules;

namespace Gachnang.Core.Rules;

/// <summary>Contains tests for the <see cref="PrimaryConstructorAnalyzer" />.</summary>
public sealed class PrimaryConstructorAnalyzerTests
{
    /// <summary>Tests that a primary constructor in a class is not allowed.</summary>
    [Fact(DisplayName = "PrimaryConstructor_NotAllowed")]
    public async Task PrimaryConstructor_NotAllowed_Async()
    {
        const string testCode = """
                                namespace TestNamespace
                                {
                                    public class TestClass(string value)
                                    {
                                        public override string ToString()
                                        {
                                            return value;
                                        }
                                    }
                                }
                                """;
        DiagnosticResult expected =
            new DiagnosticResult(RuleIdentifiers.Common.PrimaryConstructor, DiagnosticSeverity.Warning).WithLocation(
                3,
                18);

        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Tests that a primary constructor in a record is allowed.</summary>
    [Fact(DisplayName = "PrimaryConstructor_Record_Allowed")]
    public async Task PrimaryConstructor_Record_Allowed_Async()
    {
        const string testCode = """
                                namespace TestNamespace
                                {
                                    public record TestClass(string Value);
                                }

                                namespace System.Runtime.CompilerServices
                                {
                                    internal static class IsExternalInit {}
                                }
                                """;

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Tests that a class with a default constructor is allowed.</summary>
    [Fact(DisplayName = "PrimaryConstructor_DefaultConstructor_Allowed")]
    public async Task PrimaryConstructor_DefaultConstructor_Allowed_Async()
    {
        const string testCode = """
                                namespace TestNamespace
                                {
                                    public class TestClass
                                    {
                                        public override string ToString()
                                        {
                                            return "test";
                                        }
                                    }
                                }
                                """;

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Tests that a class with a regular constructor is allowed.</summary>
    [Fact(DisplayName = "PrimaryConstructor_ClassConstructor_Allowed")]
    public async Task PrimaryConstructor_ClassConstructor_Allowed_Async()
    {
        const string testCode = """
                                namespace TestNamespace
                                {
                                    public class TestClass
                                    {
                                        private readonly string value;

                                        public TestClass(string value)
                                        {
                                            this.value = value; 
                                        }

                                        public override string ToString()
                                        {
                                            return value;
                                        }
                                    }
                                }
                                """;

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Tests that a primary constructor in a class with other constructors is not allowed.</summary>
    [Fact(DisplayName = "PrimaryConstructor_PrimaryWithOtherConstructors_NotAllowed")]
    public async Task PrimaryConstructor_PrimaryWithOtherConstructors_NotAllowed_Async()
    {
        const string testCode = """
                                namespace TestNamespace
                                {
                                    public class TestClass(string value)
                                    {
                                        public TestClass() : this("test")
                                        {
                                        }

                                        public override string ToString()
                                        {
                                            return value;
                                        }
                                    }
                                }
                                """;
        DiagnosticResult expected =
            new DiagnosticResult(RuleIdentifiers.Common.PrimaryConstructor, DiagnosticSeverity.Warning).WithLocation(
                3,
                18);

        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Verifies the analyzer against the provided source code and expected diagnostics.</summary>
    /// <param name="source">The source code to analyze.</param>
    /// <param name="expected">The expected diagnostics.</param>
    private static Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        CSharpAnalyzerTestLangVersion12<PrimaryConstructorAnalyzer, DefaultVerifier> test = new() { TestCode = source };

        test.ExpectedDiagnostics.AddRange(expected);

        return test.RunAsync();
    }
}