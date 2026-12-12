namespace Gachnang.Core.Entities;

/// <summary>Represents entity that may have a last modification time.</summary>
public interface IHasLastModificationTime
{
    /// <summary>Gets or set last modified time.</summary>
    DateTimeOffset? LastModificationTime { get; set; }
}
