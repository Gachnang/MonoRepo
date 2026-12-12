using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gachnang.Core.Analyzers.Rules;

#pragma warning disable CS1574, CS1584, CS1581, CS1580, CS1547 // XML comment has cref attribute that could not be resolved: Because it is not referenced in this project
/// <summary>
///     Analyzes C# syntax to detect and report the use of
///     <see cref="Gachnang.Core.Extensions.QueryableExtensions.GetMaxConcurrencyTokenAsync" /> with entities of type
///     ISoftDelete but without disable of DatabaseFilterForSoftDelete.
/// </summary>
#pragma warning restore CS1574, CS1584, CS1581, CS1580, CS1547
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GetMaxConcurrencyTokenAnalyzer : DiagnosticAnalyzer
{
    private const string RuleMessage
        = "The use of GetMaxConcurrencyToken with entities of type ISoftDelete should disable the DatabaseFilterForSoftDelete";

    private static readonly DiagnosticDescriptor Rule = new(
        RuleIdentifiers.Persistence.GetMaxConcurrencyToken,
        RuleMessage,
        RuleMessage,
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
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static bool ImplementsISoftDelete(ITypeSymbol typeArg)
    {
        // Check all interfaces, direct and indirect, by metadata name
        foreach (INamedTypeSymbol? i in typeArg.AllInterfaces)
        {
            if (i.ToDisplayString().Equals("Gachnang.Core.Entities.ISoftDelete", StringComparison.Ordinal))
            {
                return true;
            }
        }

        // Also check if the type itself is ISoftDelete
        if (typeArg.ToDisplayString().Equals("Gachnang.Core.Entities.ISoftDelete", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        InvocationExpressionSyntax invocation = (InvocationExpressionSyntax)context.Node;
        SemanticModel semanticModel = context.SemanticModel;

        // Check if the method called is GetMaxConcurrencyTokenAsync
        SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocation, context.CancellationToken);
        IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol;
        if (methodSymbol == null)
        {
            return;
        }

        if (!methodSymbol.Name.Equals("GetMaxConcurrencyTokenAsync", StringComparison.Ordinal))
        {
            return;
        }

        if (methodSymbol.ContainingType == null ||
            !methodSymbol.ContainingType.Name.Equals("QueryableExtensions", StringComparison.Ordinal))
        {
            return;
        }

        // Check the type argument of IQueryable<T>
        ExpressionSyntax? receiver = invocation.Expression is MemberAccessExpressionSyntax memberAccess
            ? memberAccess.Expression
            : null;
        if (receiver == null)
        {
            return;
        }

        INamedTypeSymbol? receiverType
            = semanticModel.GetTypeInfo(receiver, context.CancellationToken).Type as INamedTypeSymbol;
        if (receiverType == null)
        {
            return;
        }

        if (!receiverType.AllInterfaces.Any(i => i.Name.Equals("IQueryable", StringComparison.Ordinal)))
        {
            return;
        }

        ITypeSymbol? typeArg = receiverType.TypeArguments.FirstOrDefault();
        if (typeArg == null || !ImplementsISoftDelete(typeArg))
        {
            return;
        }

        // Check if inside a using block or preceded by a using statement that disables DatabaseFilterForSoftDelete
        if (IsInsideSoftDeleteDisableBlock(invocation) || IsPrecededBySoftDeleteDisableStatement(invocation))
        {
            return;
        }

        // Report diagnostic on the invocation
        context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.GetLocation()));
    }

    private static bool IsInsideSoftDeleteDisableBlock(SyntaxNode node)
    {
        // Traverse up to find a using block: "using (...) { ... }"
        SyntaxNode? current = node.Parent;
        while (current != null)
        {
            if (current is UsingStatementSyntax usingStmt)
            {
                string? expr = usingStmt.Expression?.ToString();
                if (expr != null && expr.Contains("SoftDelete.Disable()"))
                {
                    return true;
                }
            }

            current = current.Parent;
        }

        return false;
    }

    private static bool IsPrecededBySoftDeleteDisableStatement(SyntaxNode node)
    {
        // Find the containing statement (return, expression, etc.) "using var x = ...;" 
        SyntaxNode? statement = node;
        while (statement != null && !(statement is StatementSyntax))
        {
            statement = statement.Parent;
        }

        if (statement is StatementSyntax stmt && stmt.Parent is BlockSyntax block)
        {
            int index = block.Statements.IndexOf(stmt);
            if (index > 0)
            {
                StatementSyntax prev = block.Statements[index - 1];
                if (prev is LocalDeclarationStatementSyntax localDecl && localDecl.UsingKeyword != default(SyntaxToken))
                {
                    foreach (VariableDeclaratorSyntax variable in localDecl.Declaration.Variables)
                    {
                        string? init = variable.Initializer?.Value.ToString();
                        if (init != null && init.Contains("SoftDelete.Disable()"))
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }
}
