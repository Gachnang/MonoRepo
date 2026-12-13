namespace Gachnang.Core.Entities;

/// <summary>Represents entity with last modification information (who and when modified lastly).</summary>
public interface IHasLastModificationTimeAndLastModifier : IHasLastModificationTime, IHasLastModifier;
