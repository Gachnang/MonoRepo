namespace Gachnang.Core.Common;

/// <summary>Represents a generator for GUIDs.</summary>
public interface IGuidGenerator
{
    /// <summary>Creates a new GUID.</summary>
    Guid Create();
}
