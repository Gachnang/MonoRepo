using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gachnang.Core.Analyzers.Rules;

#pragma warning disable CS1574, CS1584, CS1581, CS1580, CS1547 // XML comment has cref attribute that could not be resolved: Because it is not referenced in this project
/// <summary>
///     Analyzes C# syntax to detect and report the use of <see cref="Gachnang.Core.Types.Result" />. All results
///     should be checked for success or failure, for that the result should be at least saved to a variable or returned.
/// </summary>
#pragma warning restore CS1574, CS1584, CS1581, CS1580, CS1547
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResultPatternCheckAnalyzer : DiagnosticAnalyzer
{
    private const string RuleMessage = "Results should always be checked if it is a failure or success";

    private static readonly DiagnosticDescriptor Rule = new(
        RuleIdentifiers.Common.ResultPatternCheck,
        RuleMessage,
        RuleMessage,
        RuleCategories.Usage,
        DiagnosticSeverity.Warning,
        true,
        "When you don't check the result, you're not sure, if the operation succeeded.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeExpressionStatement, SyntaxKind.ExpressionStatement);
    }

    private static void AnalyzeExpressionStatement(SyntaxNodeAnalysisContext context)
    {
        ExpressionStatementSyntax statement = (ExpressionStatementSyntax)context.Node;
        ExpressionSyntax expression = statement.Expression;

        ExpressionSyntax? expressionForTypeCheck;
        Location? locationForDiagnostic;

        if (expression is AwaitExpressionSyntax awaitExpr)
        {
            expressionForTypeCheck = awaitExpr; // awaited expression yields the underlying type
            // Prefer to report at the inner invocation when available to match expected locations
            if (awaitExpr.Expression is InvocationExpressionSyntax awaitedInvocation)
            {
                locationForDiagnostic = awaitedInvocation.GetLocation();
            }
            else
            {
                locationForDiagnostic = awaitExpr.GetLocation();
            }
        }
        else if (expression is InvocationExpressionSyntax invocation)
        {
            expressionForTypeCheck = invocation;
            locationForDiagnostic = invocation.GetLocation();
        }
        else
        {
            // Assignments or other expressions (e.g., declarations) are allowed and should not warn.
            return;
        }

        TypeInfo typeInfo = context.SemanticModel.GetTypeInfo(expressionForTypeCheck, context.CancellationToken);
        if (typeInfo.Type is not INamedTypeSymbol producedType)
        {
            return;
        }

        if (!IsResultType(producedType))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, locationForDiagnostic));
    }

    private static bool IsResultType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol named)
        {
            INamedTypeSymbol original = named.OriginalDefinition;
            if (original.Arity == 2 && original.Name.Equals("Result", StringComparison.Ordinal))
            {
                string ns = original.ContainingNamespace.ToDisplayString();
                if (ns.Equals("Gachnang.Core.Types", StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
