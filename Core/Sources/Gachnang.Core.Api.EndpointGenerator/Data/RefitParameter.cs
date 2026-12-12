using Microsoft.CodeAnalysis;

namespace Gachnang.Core.Api.EndpointGeneration.Data;

/// <summary>Wraps a method parameter symbol for use in endpoint generation.</summary>
public class RefitParameter
{
    /// <summary>Creates a wrapper around the given parameter symbol.</summary>
    public RefitParameter(IParameterSymbol parameterSymbol)
    {
        ParameterSymbol = parameterSymbol;
    }

    /// <summary>The underlying Roslyn parameter symbol.</summary>
    public IParameterSymbol ParameterSymbol { get; }
}
