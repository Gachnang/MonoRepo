using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using Gachnang.Core.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Gachnang.Core.Types;

// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Repositories;

/// <summary>
///     Defines abstract implementation of repository for <see cref="IRepository{TEntity}" />.
///     <para>
///         Like EF itself, this repository is not thread safe and should not be used in multiple threads at the same
///         time.
///     </para>
/// </summary>
/// <typeparam name="TDbContext">The type of the database context.</typeparam>
/// <typeparam name="TEntity">The type of the entity this repository works with.</typeparam>
/// <typeparam name="TDatabaseFilters">The type of the database filters of <typeparamref name="TDbContext" />.</typeparam>
/// <typeparam name="TDatabaseTriggers">The type of the database triggers of <typeparamref name="TDbContext" />.</typeparam>
public abstract class Repository<TDbContext, TEntity, TDatabaseFilters, TDatabaseTriggers> : IRepository<TEntity>
    where TDbContext : GachnangDbContext<TDatabaseFilters, TDatabaseTriggers>
    where TEntity : class
    where TDatabaseFilters : class, IDatabaseFilters
    where TDatabaseTriggers : class, IDatabaseTriggers
{
    /// <summary>Initializes a new instance of the <see cref="Repository{TDbContext, TEntity}" /> class.</summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="logger">The logger.</param>
    protected Repository(
        TDbContext dbContext,
        ILogger<Repository<TDbContext, TEntity, TDatabaseFilters, TDatabaseTriggers>>? logger = null)
    {
        DbContext = dbContext;
        Logger = logger;
    }

    /// <summary>
    ///     Gets the database context.
    ///     <para>
    ///         You should not need to use this property directly and certainly not outside the repository. For querying, use
    ///         <see cref="GetQueryable" /> and for changes, use <see cref="GetDbSet" />.
    ///     </para>
    /// </summary>
    protected TDbContext DbContext { get; }

    /// <summary>Gets the logger.</summary>
    protected ILogger<Repository<TDbContext, TEntity, TDatabaseFilters, TDatabaseTriggers>>? Logger { get; }

    /// <inheritdoc />
    public virtual async ValueTask<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        return (await GetDbSet().AddAsync(entity, cancellationToken)).Entity;
    }

    /// <inheritdoc />
    public virtual async ValueTask<IReadOnlyList<TEntity>> AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        List<TEntity> addedEntities = entities.TryGetNonEnumeratedCount(out int count)
            ? new(count)
            : new List<TEntity>();

        foreach (TEntity entity in entities)
        {
            addedEntities.Add(await AddAsync(entity, cancellationToken));
        }

        return addedEntities;
    }

    /// <inheritdoc />
    public virtual async ValueTask<TEntity> RemoveAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        // we need previous values for triggers, make sure to get them before deleting:
        // is AsNoTracking was false by requesting this entity, the operation will take no time
        // is AsNoTracking was true by requesting this entity, the operation throws InvalidOperationException

        DbSet<TEntity> dbSet = GetDbSet();
        EntityEntry<TEntity>? existingEntity = await dbSet.FindEntityLocallyAsync(entity, cancellationToken);

        if (existingEntity != null)
        {
            EntityEntry<TEntity> removedEntity = dbSet.Remove(existingEntity.Entity);
            return removedEntity.Entity;
        }

        // if existingEntity is not found, we can't remove it
        throw new InvalidOperationException(
            "The entity could not be deleted: The entity could not be found on tracked entities, make sure to request the entity from the database with tracking enabled.");
    }

    /// <inheritdoc />
    public virtual async ValueTask<IReadOnlyList<TEntity>> RemoveRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        List<TEntity> removedEntities = [];
        foreach (TEntity entity in entities)
        {
            removedEntities.Add(await RemoveAsync(entity, cancellationToken));
        }

        return removedEntities;
    }

    /// <inheritdoc />
    public virtual async ValueTask<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        // we need previous values for triggers, make sure to get them before updating:
        // is AsNoTracking was false by requesting this entity, the operation will take no time
        // is AsNoTracking was true by requesting this entity, the operation throws InvalidOperationException

        DbSet<TEntity> dbSet = GetDbSet();

        EntityEntry<TEntity>? existingEntity = await dbSet.FindEntityAsync(entity, Logger, cancellationToken);
        if (existingEntity == null)
        {
            throw new InvalidOperationException(
                "The entity could not be updated: The entity could not be found on tracked entities, make sure to request the entity from the database with tracking enabled.");
        }

        if (existingEntity.State != EntityState.Added)
        {
            // update only if not added, otherwise EF will complain
            existingEntity.State = EntityState.Modified;
        }

        if (existingEntity.Entity != entity)
        {
            // if existingEntity is different, copy values to existing entity and update it
            existingEntity.CurrentValues.SetValues(entity);
        }

        return entity;
    }

    /// <inheritdoc />
    public virtual async ValueTask<IReadOnlyList<TEntity>> UpdateRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        List<TEntity> updatedEntities = [];
        foreach (TEntity entity in entities)
        {
            updatedEntities.Add(await UpdateAsync(entity, cancellationToken));
        }

        return updatedEntities;
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(
        OrderString? sortOrder = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await ApplyOrder(GetQueryable(asNoTracking), sortOrder).ToListAsync(cancellationToken);
    }

    /// <summary>
    ///     Gets the <see cref="IQueryable{TEntity}" /> for the entity to make queries.
    ///     <para>
    ///         Calls <see cref="GetDbSet" />, applies <see cref="ApplyNavigationProperties" /> and AsNoTracking if
    ///         requested. Allows to always include navigation properties and for better performance than
    ///         <see cref="DbContext.Set{TEntity}()" /> when accessing right set on context directly.
    ///     </para>
    ///     <para>
    ///         For global filters, use the <typeparamref name="TDbContext" /> with <see cref="Filters.IDatabaseFilters" />
    ///         to apply them.
    ///     </para>
    /// </summary>
    /// <param name="asNoTracking">
    ///     If set to <see langword="true" />, the change tracker will not track the returned entities.
    ///     <para>
    ///         If you intend to make changes to the entities, use <see langword="false" /> to allow trigger to detect
    ///         changes. This is the default behavior of Entity Framework and also the default value of this parameter. If you
    ///         only need to read the data and not make changes, use <see langword="true" /> to improve performance.
    ///     </para>
    /// </param>
    protected IQueryable<TEntity> GetQueryable(bool asNoTracking = false)
    {
        IQueryable<TEntity> queryable = ApplyNavigationProperties(GetDbSet(), asNoTracking);
        return asNoTracking ? queryable.AsNoTracking() : queryable;
    }

    /// <summary>
    ///     Retrieves entities matching the specified predicate, including any local changes that have not yet been saved
    ///     to the database.
    ///     <para>Includes global filters based on <typeparamref name="TDbContext" />. Does not work with joins.</para>
    /// </summary>
    protected async Task<List<TEntity>> GetWithLocalChangesAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(
            GetDbSet(),
            ApplyNavigationProperties(GetDbSet()),
            predicate,
            cancellationToken);
    }

    /// <summary>
    ///     Retrieves entities matching the specified predicate, including any local changes that have not yet been saved
    ///     to the database.
    ///     <para>Includes global filters based on <typeparamref name="TDbContext" />. Does not work with joins.</para>
    /// </summary>
    protected async Task<List<T>> GetWithLocalChangesAsync<T>(
        DbSet<T> dbSet,
        IQueryable<T> queryWithNavigationProperties,
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
        where T : class
    {
        await queryWithNavigationProperties.Where(predicate).LoadAsync(cancellationToken);
        return DbContext.ApplyDatabaseFilters(dbSet.Local).Where(predicate.Compile()).ToList();
    }

    /// <summary>
    ///     Retrieves first or default entity matching the specified predicate, including any local changes that have not
    ///     yet been saved to the database.
    ///     <para>Includes global filters based on <typeparamref name="TDbContext" />. Does not work with joins.</para>
    /// </summary>
    protected async Task<TEntity?> GetFirstOrDefaultWithLocalChangesAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            GetDbSet(),
            ApplyOrder(ApplyNavigationProperties(GetDbSet())),
            predicate,
            cancellationToken);
    }

    /// <summary>
    ///     Retrieves first or default entity matching the specified predicate, including any local changes that have not
    ///     yet been saved to the database.
    ///     <para>Includes global filters based on <typeparamref name="TDbContext" />. Does not work with joins.</para>
    /// </summary>
    private async Task<T?> GetFirstOrDefaultWithLocalChangesAsync<T>(
        DbSet<T> dbSet,
        IQueryable<T> queryWithNavigationProperties,
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default)
        where T : class
    {
        await queryWithNavigationProperties.Where(predicate).Take(1).LoadAsync(cancellationToken);
        return DbContext.ApplyDatabaseFilters(dbSet.Local).FirstOrDefault(predicate.Compile());
    }

    /// <summary>
    ///     Applies navigation properties to the given <see cref="IQueryable{TEntity}" />.
    ///     <para>
    ///         For global filters, use the <typeparamref name="TDbContext" /> with <see cref="Filters.IDatabaseFilters" />
    ///         to apply them. Don't add any filtering here, otherwise when calling a "...WithLocalChanges..." method, the
    ///         local entities won't be filtered correctly.
    ///     </para>
    ///     <para>
    ///         Used for <see cref="GetQueryable" /> to apply additional options like including navigation properties.
    ///         Override this method to customize the queryable for the repository.
    ///     </para>
    /// </summary>
    /// <param name="queryable">The queryable to apply the navigation properties to.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    protected virtual IQueryable<TEntity> ApplyNavigationProperties(
        IQueryable<TEntity> queryable,
        bool asNoTracking = false)
    {
        return queryable;
    }

    /// <summary>
    ///     Gets the <see cref="DbSet{TEntity}" /> for the entity to make changes.
    ///     <para>
    ///         For better performance, consider override this method and use the right property on <see cref="DbContext" />
    ///         directly.
    ///     </para>
    ///     <para>For querying, use <see cref="GetQueryable" />.</para>
    /// </summary>
    protected virtual DbSet<TEntity> GetDbSet()
    {
        return DbContext.Set<TEntity>();
    }

    /// <summary>
    ///     Applies ordering to a queryable collection based on a specified sort order.
    ///     <para>
    ///         The method should use the
    ///         <see cref="QueryableExtensions.OrderBy{TSource}(IQueryable{TSource}, string, bool)" /> extension method to
    ///         apply the requested ordering and when the result is not ordered or no order is requested, it should apply a
    ///         default ordering.
    ///     </para>
    /// </summary>
    /// <param name="query">The collection of entities to be ordered.</param>
    /// <param name="sortOrder">
    ///     A string representing the orderings to apply.
    ///     <para>
    ///         The format is a comma-separated list of property names. Optionally followed by " desc", other values are
    ///         ignored.
    ///     </para>
    ///     <para>
    ///         If the property or field is not found, the ordering will be ignored and not added. Is not ordering is given,
    ///         the default one for the requested entity will be used.
    ///     </para>
    ///     <example>"Name, Id desc"</example>
    /// </param>
    protected virtual IQueryable<TEntity> ApplyOrder(IQueryable<TEntity> query, OrderString? sortOrder = null)
    {
        return query.OrderBy(sortOrder);
    }
}

/// <summary>
///     Defines abstract implementation of repository for <see cref="IRepository{TEntity, TKey}" />.
///     <para>
///         Like EF itself, this repository is not thread safe and should not be used in multiple threads at the same
///         time.
///     </para>
/// </summary>
/// <typeparam name="TDbContext">The type of the database context.</typeparam>
/// <typeparam name="TEntity">The type of the entity this repository works with.</typeparam>
/// <typeparam name="TKey">The type of the <typeparamref name="TEntity" /> identifier.</typeparam>
public abstract class Repository<TDbContext, TEntity, TKey> : Repository<TDbContext, TEntity>,
    IRepository<TEntity, TKey>
    where TDbContext : GachnangDbContext where TEntity : class, IEntity<TKey> where TKey : struct, IEquatable<TKey>
{
    /// <summary>Initializes a new instance of the <see cref="Repository{TDbContext, TEntity, TKey}" /> class.</summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="logger">The logger.</param>
    protected Repository(TDbContext dbContext, ILogger<Repository<TDbContext, TEntity, TKey>>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public virtual Task<TEntity?> GetByIdAsync(
        TKey id,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return GetQueryable(asNoTracking).FirstOrDefaultAsync(entity => entity.Id.Equals(id), cancellationToken);
    }

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<TEntity>> GetByIdsAsync(
        IEnumerable<TKey> ids,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking).Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override IQueryable<TEntity> ApplyOrder(IQueryable<TEntity> query, OrderString? sortOrder = null)
    {
        query = query.OrderBy(sortOrder, out bool isOrdered);
        if (!isOrdered)
        {
            // Default ordering by id asc
            query = query.OrderBy(x => x.Id);
        }

        return query;
    }
}

/// <summary>
///     Defines abstract implementation of repository for <see cref="IRepository{TEntity}" />.
///     <para>
///         Like EF itself, this repository is not thread safe and should not be used in multiple threads at the same
///         time.
///     </para>
/// </summary>
/// <typeparam name="TDbContext">The type of the database context.</typeparam>
/// <typeparam name="TEntity">The type of the entity this repository works with.</typeparam>
public abstract class
    Repository<TDbContext, TEntity> : Repository<TDbContext, TEntity, IDatabaseFilters, IDatabaseTriggers>
    where TDbContext : GachnangDbContext where TEntity : class
{
    /// <inheritdoc />
    protected Repository(
        TDbContext dbContext,
        ILogger<Repository<TDbContext, TEntity, IDatabaseFilters, IDatabaseTriggers>>? logger = null) : base(
        dbContext,
        logger)
    {
    }
}
