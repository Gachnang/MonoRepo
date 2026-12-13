using System.Collections.Concurrent;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Contexts;

internal sealed class DbContextMetadata : IDbContextMetadata
{
    private readonly ConcurrentDictionary<Type, IEntityKeyMetadataEntry> _entityKeyMetadataEntries = new();
    private readonly ConcurrentDictionary<Type, IHasHistoryMetadataEntry> _hasHistoryMetadataEntries = new();

    /// <inheritdoc />
    public IReadOnlyDictionary<Type, IEntityKeyMetadataEntry> EntityKeyMetadataEntries =>
        _entityKeyMetadataEntries.AsReadOnly();

    /// <inheritdoc />
    public IHasHistoryMetadata HasHistoryMetadata { get; } = new HasHistoryHelper.HasHistoryMetadata();

    /// <inheritdoc />
    public IReadOnlyDictionary<Type, IHasHistoryMetadataEntry> HasHistoryMetadataEntries =>
        _hasHistoryMetadataEntries.AsReadOnly();

    public void AddEntityKeyMetadataEntry(IEntityKeyMetadataEntry entityKeyMetadataEntry)
    {
        if (entityKeyMetadataEntry.EntityKeyType != null)
        {
            _entityKeyMetadataEntries[entityKeyMetadataEntry.EntityKeyType] = entityKeyMetadataEntry;
        }
    }

    public void AddHasHistoryMetadataEntry(IHasHistoryMetadataEntry? hasHistoryMetadataEntry)
    {
        if (hasHistoryMetadataEntry?.EntityType != null)
        {
            _hasHistoryMetadataEntries[hasHistoryMetadataEntry.EntityType] = hasHistoryMetadataEntry;
        }
    }
}
