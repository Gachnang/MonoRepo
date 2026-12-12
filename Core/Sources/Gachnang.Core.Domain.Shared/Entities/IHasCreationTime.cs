namespace Gachnang.Core.Entities;

/// <summary>Represents entity that have a creation time.</summary>
public interface IHasCreationTime
{
    /// <summary>Gets or sets creation time.</summary>
    DateTimeOffset CreationTime { get; set; }
}
