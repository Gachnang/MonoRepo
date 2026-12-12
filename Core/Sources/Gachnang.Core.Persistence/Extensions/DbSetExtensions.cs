using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="DbSet{TEntity}" />.</summary>
public static class DbSetExtensions
{
    /// <summary>
    ///     Finds an entity by its primary key values. If the entity is being tracked by the context, then it is returned
    ///     immediately without making a request to the database. Otherwise, a query is made to the database for an entity with
    ///     the primary key values and this entity, if found, is attached to the context and returned. If no entity is found,
    ///     then <see langword="null" /> is returned.
    ///     <para>
    ///         This method gets called in the repository to make sure triggers work correctly when updating or deleting
    ///         entities. It is a guard and fallback in case AsNoTracking is used wrongly.
    ///     </para>
    ///     <para>
    ///         If it has to make a query to the database, a warning is logged to make sure the developer is aware of the
    ///         potential performance issue.
    ///     </para>
    /// </summary>
    /// <remarks>
    ///     See <see href="https://aka.ms/efcore-docs-find">Using Find and FindAsync</see> for more information and
    ///     examples.
    /// </remarks>
    /// <typeparam name="TEntity">The type of entity to find.</typeparam>
    /// <param name="dbSet">The <see cref="DbSet{TEntity}" /> to find the entity in.</param>
    /// <param name="entity">The entity to find.</param>
    /// <param name="logger">
    ///     An optional logger to log warning when the entity is not found in the context and a query is made
    ///     to the database.
    /// </param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
    internal static async ValueTask<EntityEntry<TEntity>?> FindEntityAsync<TEntity>(
        this DbSet<TEntity> dbSet,
        TEntity entity,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        // Check if the entity is already being tracked by the context
        EntityEntry<TEntity>? trackedEntity = await dbSet.FindEntityLocallyAsync(entity, cancellationToken);
        if (trackedEntity != null)
        {
            return trackedEntity;
        }

        // Find the primary key of the entity
        IKey? primaryKey = dbSet.EntityType.FindPrimaryKey();
        object?[]? keyValues = primaryKey?.Properties.Select(p => p.GetGetter().GetClrValue(entity)).ToArray();

        logger?.LogWarning(
            "Entity of type {EntityTypeName} with primary key values {EntityPrimaryKeyValues} was not found in the context. A query will be made to the database, this could be a big performance issue!\nMake sure to not use this method",
            typeof(TEntity).Name,
            keyValues);

        // Find the entity by its primary key values
        TEntity? entityFromDb = await dbSet.FindAsync(keyValues, cancellationToken);
        return entityFromDb == null ? null : dbSet.Entry(entityFromDb);
    }

    /// <summary>
    ///     Finds an entity by its reference. If the entity is not being tracked by the context, then
    ///     <see langword="null" /> is returned.
    ///     <para>Does not make a request to the database. For that, use <see cref="FindEntityAsync{TEntity}" />.</para>
    /// </summary>
    /// <remarks>
    ///     See <see href="https://aka.ms/efcore-docs-find">Using Find and FindAsync</see> for more information and
    ///     examples.
    /// </remarks>
    /// <typeparam name="TEntity">The type of entity to find.</typeparam>
    /// <param name="dbSet">The <see cref="DbSet{TEntity}" /> to find the entity in.</param>
    /// <param name="entity">The entity to find.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> to observe while waiting for the task to complete.</param>
    public static ValueTask<EntityEntry<TEntity>?> FindEntityLocallyAsync<TEntity>(
        this DbSet<TEntity> dbSet,
        TEntity entity,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        // Check if the entity is already being tracked by the context
        TEntity? trackedEntity = dbSet.Local.FirstOrDefault(e => e == entity);
        if (trackedEntity != null)
        {
            // if we do this without checking the local first, EF Core will add it to tracking.
            return ValueTask.FromResult<EntityEntry<TEntity>?>(dbSet.Entry(trackedEntity));
        }

        return ValueTask.FromResult<EntityEntry<TEntity>?>(null);
    }
}
