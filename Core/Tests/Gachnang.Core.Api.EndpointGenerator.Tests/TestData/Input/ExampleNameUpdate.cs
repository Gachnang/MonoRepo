namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>Partial update payload used by PATCH operations.</summary>
public sealed class ExampleNameUpdate
{
    /// <summary>The new name to apply.</summary>
    public string? Name { get; set; }
}
