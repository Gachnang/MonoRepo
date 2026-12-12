using Microsoft.CodeAnalysis;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>Factory for the diagnostics reported by the endpoint generator.</summary>
internal static class Diagnostics
{
    private const string IdPrefix = "GA007";
    private const string Category = "EndpointGenerator";

    /// <summary>Builds an error diagnostic for a generator crash.</summary>
    internal static Diagnostic OnException(Exception exception)
    {
        return Diagnostic.Create(
            new(
                $"{IdPrefix}000",
                "Error generating controller for Refit interface",
                $"An error occurred while generating the controller for Refit interface: {exception.Message}",
                Category,
                DiagnosticSeverity.Error,
                true),
            Location.None);
    }

    /// <summary>Reports that the controller class has unsupported accessibility.</summary>
    internal static Diagnostic ControllerWrongAccessibility(INamedTypeSymbol namedTypeSymbol)
    {
        return Diagnostic.Create(
            new(
                $"{IdPrefix}001",
                "Unsupported controller class accessibility",
                "The controller need to be internal or public to be called.",
                Category,
                DiagnosticSeverity.Error,
                true),
            namedTypeSymbol.Locations.FirstOrDefault() ?? Location.None);
    }

    /// <summary>
    ///     Reports a warning when the same produces status code is declared more than once on an endpoint method. The
    ///     duplicate is ignored so generation never crashes; this diagnostic surfaces the mistake to fix.
    /// </summary>
    /// <summary>Reports a warning when the same produces status code is declared more than once.</summary>
    internal static Diagnostic DuplicateProduces(IMethodSymbol methodSymbol, int statusCode)
    {
        return Diagnostic.Create(
            new(
                $"{IdPrefix}003",
                "Duplicate produces attribute",
                $"The endpoint {methodSymbol.Name} declares the produces status code {statusCode} more than once; duplicates are ignored.",
                Category,
                DiagnosticSeverity.Warning,
                true),
            methodSymbol.Locations.FirstOrDefault() ?? Location.None);
    }

    /// <summary>Reports that the endpoint class must implement the generated interface.</summary>
    internal static Diagnostic ControllerWrongInheritance(INamedTypeSymbol namedTypeSymbol, string expectedInterface)
    {
        return Diagnostic.Create(
            new(
                $"{IdPrefix}002",
                "Endpoint needs to implement the generated interface",
                $"The endpoint needs to implement {expectedInterface}.",
                Category,
                DiagnosticSeverity.Warning,
                true),
            namedTypeSymbol.Locations.FirstOrDefault() ?? Location.None);
    }
}
