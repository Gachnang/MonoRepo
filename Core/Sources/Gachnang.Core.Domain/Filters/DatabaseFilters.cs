namespace Gachnang.Core.Filters;

/// <summary>Declares a collection of <see cref="IDatabaseFilter" />s.</summary>
public class DatabaseFilters : IDatabaseFilters
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseFilters" /> class with the specified database filters.</summary>
    /// <param name="ownedByTenant">The filter for <see cref="Gachnang.Core.Entities.IOwnedByTenant" /> entities.</param>
    /// <param name="ownedByUser">The filter for <see cref="Gachnang.Core.Entities.IOwnedByUser" /> entities.</param>
    /// <param name="softDelete">The filter for <see cref="Gachnang.Core.Entities.ISoftDelete" /> entities.</param>
    public DatabaseFilters(
        IDatabaseFilterForOwnedByTenant ownedByTenant,
        IDatabaseFilterForOwnedByUser ownedByUser,
        IDatabaseFilterForSoftDelete softDelete)
    {
        OwnedByTenant = ownedByTenant;
        OwnedByUser = ownedByUser;
        SoftDelete = softDelete;
    }

    /// <inheritdoc />
    public IDatabaseFilterForOwnedByTenant OwnedByTenant { get; }

    /// <inheritdoc />
    public IDatabaseFilterForOwnedByUser OwnedByUser { get; }

    /// <inheritdoc />
    public IDatabaseFilterForSoftDelete SoftDelete { get; }
}
