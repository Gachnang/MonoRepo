namespace Gachnang.Core.Api;

/// <summary>Marks a controller class for endpoint generation with the given Refit interface.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
// ReSharper disable once UnusedTypeParameter Reason: Is used inside the source generator to generate endpoints for the given Refit interface.
public sealed class EndpointForRefitAttribute<TInterface> : Attribute
{
}