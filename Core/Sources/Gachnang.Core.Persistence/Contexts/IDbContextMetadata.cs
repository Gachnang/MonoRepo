namespace Gachnang.Core.Contexts;

/// <summary>Represents metadata for a database context.</summary>
public interface IDbContextMetadata
{
    /// <summary>Gets a dictionary mapping entity types to their corresponding entity key metadata.</summary>
    IReadOnlyDictionary<Type, IEntityKeyMetadataEntry> EntityKeyMetadataEntries { get; }

    /// <summary>Gets metadata for entities with history tracking.</summary>
    IHasHistoryMetadata HasHistoryMetadata { get; }

    /// <summary>Gets a collection that maps types to their associated history metadata entry handlers.</summary>
    IReadOnlyDictionary<Type, IHasHistoryMetadataEntry> HasHistoryMetadataEntries { get; }
}
