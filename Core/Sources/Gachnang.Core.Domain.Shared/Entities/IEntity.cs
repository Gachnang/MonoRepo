namespace Gachnang.Core.Entities;

/// <summary>Represents an entity.</summary>
public interface IEntity<TKey>
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>The unique identifier for this entity.</summary>
    TKey Id { get; set; }
}
