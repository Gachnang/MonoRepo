namespace Gachnang.Core.Filters;

/// <summary>Represents a collection of <see cref="IDatabaseFilter" />s.</summary>
public interface IDatabaseFilters
{
    /// <summary>The filter for <see cref="Gachnang.Core.Entities.IOwnedByTenant" /> entities.</summary>
    IDatabaseFilterForOwnedByTenant OwnedByTenant { get; }

    /// <summary>The filter for <see cref="Gachnang.Core.Entities.IOwnedByUser" /> entities.</summary>
    IDatabaseFilterForOwnedByUser OwnedByUser { get; }

    /// <summary>The filter for <see cref="Gachnang.Core.Entities.ISoftDelete" /> entities.</summary>
    IDatabaseFilterForSoftDelete SoftDelete { get; }
}
