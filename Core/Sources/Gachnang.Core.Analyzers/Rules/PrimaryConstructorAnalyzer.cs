using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gachnang.Core.Analyzers.Rules;

/// <summary>Analyzes C# syntax to detect and report the use of primary constructors in class declarations.</summary>
/// <remarks>
///     This analyzer identifies primary constructors in class declarations and reports a diagnostic warning. Primary
///     constructors are discouraged in classes due to limitations such as lack of access modifiers, inability to use the
///     <see langword="readonly" /> modifier, performance concerns, and potential violations of parameter/field naming
///     conventions.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PrimaryConstructorAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        RuleIdentifiers.Common.PrimaryConstructor,
        "Primary constructors should not be used on class",
        "Primary constructors should not be used on class",
        RuleCategories.Usage,
        DiagnosticSeverity.Warning,
        true,
        "Primary constructors should not be used on class because of performance, lack of access-modifier, readonly modifier and breaking of parameter/field naming convention.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(AnalyzeSyntaxNode, SyntaxKind.ParameterList);
    }

    [ExcludeFromCodeCoverage] // justification: Just a guard to make sure we get ParameterListSyntax
    private static void AnalyzeSyntaxNode(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is ParameterListSyntax parameterList)
        {
            AnalyzeSyntaxNode(context, parameterList);
        }
        else
        {
            // should never happen
            throw new InvalidOperationException(
                "This analyzer is supposed to be triggered only on ParameterListSyntax nodes.");
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AnalyzeSyntaxNode(SyntaxNodeAnalysisContext context, ParameterListSyntax parameterList)
    {
        // Is the parameter list part of a class?
        if (parameterList.Parent is not ClassDeclarationSyntax classDeclaration)
        {
            // not a class, maybe a method or record
            return;
        }

        // Report a diagnostic on the class name itself.
        Diagnostic diagnostic = Diagnostic.Create(Rule, classDeclaration.Identifier.GetLocation());
        context.ReportDiagnostic(diagnostic);
    }
}
