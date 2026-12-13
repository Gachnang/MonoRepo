using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gachnang.Core.Analyzers.Rules;

/// <summary>
///     Analyzes the methods of a service that receive a concurrency token from the caller and reports the ones saving
///     an entity without comparing that token first, what makes optimistic concurrency a lie.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConcurrencyTokenValidationAnalyzer : DiagnosticAnalyzer
{
    private const string RuleMessage
        = "The Validation of the ConcurrencyToken should be done before saving of the Entity";

    private const string ConcurrencyTokenName = "ConcurrencyToken";

    private const string ServiceTypeNameSuffix = "Service";

    /// <summary>The names of the calls that hand the change over to the database.</summary>
    private static readonly string[] SaveMethodPrefixes = ["Update", "Save", "Commit", "Remove", "Delete"];

    private static readonly DiagnosticDescriptor Rule = new(
        RuleIdentifiers.Application.ConcurrencyTokenValidation,
        RuleMessage,
        RuleMessage,
        RuleCategories.Usage,
        DiagnosticSeverity.Warning,
        true,
        "A concurrency token handed in by the caller has to be compared with the token of the entity before the entity " +
        "is saved, otherwise a lost update is written to the database instead of answered with a 409.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        MethodDeclarationSyntax method = (MethodDeclarationSyntax)context.Node;
        SyntaxNode? body = method.Body ?? (SyntaxNode?)method.ExpressionBody;
        if (body == null)
        {
            // an interface or abstract declaration cannot save anything, its implementation is analyzed
            return;
        }

        if (method.Parent is not TypeDeclarationSyntax typeDeclaration ||
            !typeDeclaration.Identifier.ValueText.EndsWith(ServiceTypeNameSuffix, StringComparison.Ordinal))
        {
            return;
        }

        ParameterSyntax? tokenParameter = null;
        foreach (ParameterSyntax parameter in method.ParameterList.Parameters)
        {
            IParameterSymbol? parameterSymbol
                = context.SemanticModel.GetDeclaredSymbol(parameter, context.CancellationToken);
            if (HasConcurrencyToken(parameterSymbol?.Type))
            {
                tokenParameter = parameter;
                break;
            }
        }

        if (tokenParameter == null)
        {
            return;
        }

        InvocationExpressionSyntax? save = FindFirstSave(body);
        if (save == null)
        {
            // nothing of this method ever reaches the database
            return;
        }

        if (ComparesConcurrencyTokenBefore(body, save))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, tokenParameter.GetLocation()));
    }

    private static bool HasConcurrencyToken(ITypeSymbol? type)
    {
        if (type == null)
        {
            return false;
        }

        if (type.AllInterfaces.Any(HasTokenMember))
        {
            return true;
        }

        ITypeSymbol? baseType = type;
        while (baseType != null)
        {
            if (HasTokenMember(baseType))
            {
                return true;
            }

            baseType = baseType.BaseType;
        }

        return false;
    }

    private static bool HasTokenMember(ITypeSymbol type)
    {
        return type.GetMembers(ConcurrencyTokenName).Any(member => member is IPropertySymbol);
    }

    private static InvocationExpressionSyntax? FindFirstSave(SyntaxNode body)
    {
        foreach (InvocationExpressionSyntax invocation in body.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            string name = GetInvocationName(invocation);
            if (name.Length > 0 && SaveMethodPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return invocation;
            }
        }

        return null;
    }

    private static bool ComparesConcurrencyTokenBefore(SyntaxNode body, InvocationExpressionSyntax save)
    {
        foreach (BinaryExpressionSyntax binary in body.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            if (!binary.IsKind(SyntaxKind.EqualsExpression) && !binary.IsKind(SyntaxKind.NotEqualsExpression))
            {
                continue;
            }

            if (binary.SpanStart < save.SpanStart &&
                (RefersToConcurrencyToken(binary.Left) || RefersToConcurrencyToken(binary.Right)))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetInvocationName(InvocationExpressionSyntax invocation)
    {
        return invocation.Expression switch
               {
                   MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
                   IdentifierNameSyntax identifier           => identifier.Identifier.ValueText,
                   _                                         => string.Empty,
               };
    }

    private static bool RefersToConcurrencyToken(ExpressionSyntax expression)
    {
        if (expression is MemberAccessExpressionSyntax memberAccess &&
            memberAccess.Name.Identifier.ValueText.Equals(ConcurrencyTokenName, StringComparison.Ordinal))
        {
            return true;
        }

        return expression
            .DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Any(node => node.Name.Identifier.ValueText.Equals(ConcurrencyTokenName, StringComparison.Ordinal));
    }
}
