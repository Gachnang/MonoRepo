using Gachnang.Core.Entities;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>Example DTO.</summary>
public sealed class ExampleDto : IExample, IEntity<int>
{
    /// <inheritdoc />
    public int Id { get; set; }

    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToString()
    {
        return $"ExampleDto(Id={Id}, Name={Name})";
    }
}
