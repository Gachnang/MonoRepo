using Gachnang.Core.Entities;

namespace Gachnang.Core.Data;

/// <summary>Represents a test entity.</summary>
public interface ITestEntity : IHasHistory<TestEntityId>
{
    /// <summary>Value of the entity.</summary>
    string Value { get; set; }
}
