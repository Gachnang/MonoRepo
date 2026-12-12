using Gachnang.Core.Common;
using Gachnang.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Gachnang.Core.Contexts;

/// <summary>
///     Represents metadata for entities with history tracking, including types and constructor for a specific history
///     entry.
/// </summary>
public interface IHasHistoryMetadataEntry
{
    /// <summary>
    ///     Gets the delegate to create a <see cref="DbSet{TEntity}" /> for the <see cref="HistoryEntryType" /> as
    ///     <see cref="IQueryable" />.
    /// </summary>
    Func<DbContext, IQueryable> DbSetDelegate { get; }

    /// <summary>Gets the type of entity that is decorated with <see cref="IHasHistory{TKey}" />.</summary>
    // ReSharper disable once UnusedAutoPropertyAccessor.Global Reason: Core-Library
    Type EntityType { get; }

    /// <summary>
    ///     Gets the type of entity that implements the <see cref="IHistoryEntry{TKey}" /> entry for the
    ///     <see cref="EntityType" />.
    /// </summary>
    Type HistoryEntryType { get; }

    /// <summary>
    ///     Creates a history entry for a given entity based on its current state and activity information.
    ///     <para>
    ///         The trigger
    ///         <see cref="GachnangDbContext{TDatabaseFilters, TDatabaseTriggers}.ApplyDatabaseTriggersBeforeSave()" /> must be
    ///         called before saving changes to the database.
    ///     </para>
    /// </summary>
    /// <param name="entityEntry">Represents the entity for which a history entry is being created.</param>
    /// <param name="activityState">Contains contextual information about the activity related to the entity modification.</param>
    /// <returns>Returns the newly created history entry for the specified entity.</returns>
    EntityEntry CreateHistoryEntry(EntityEntry entityEntry, IActivityState activityState);
}
