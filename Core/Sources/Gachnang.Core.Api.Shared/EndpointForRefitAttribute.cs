using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Api;

/// <summary>Marks a controller class for endpoint generation with the given Refit interface.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
[SuppressMessage(
    "S2326",
    "S2326",
    Justification
        = "TInterface is the attribute's entire payload: the EndpointGenerator source generator reads it from AttributeData (Transformer.GetRefitInterface) to generate the endpoints of that Refit interface; the class body never references it.")]
// ReSharper disable once UnusedTypeParameter Reason: Is used inside the source generator to generate endpoints for the given Refit interface.
public sealed class EndpointForRefitAttribute<TInterface> : Attribute { }
