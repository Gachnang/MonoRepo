using Gachnang.Core.Entities;
using Gachnang.Core.Types;
using Gachnang.Core.UnitOfWorks;

namespace Gachnang.Core.Repositories;

/// <summary>Represents a repository.</summary>
/// <typeparam name="TEntity">The type of the entity this repository works with.</typeparam>
public interface IRepository<TEntity>
    where TEntity : class
{
    /// <summary>
    ///     Adds an entity to the repository.
    ///     <para>
    ///         The values are only saved when
    ///         <see cref="IUnitOfWork{TDatabaseFilters,TDatabaseTriggers}.CommitAsync(CancellationToken)" /> is called.
    ///     </para>
    /// </summary>
    /// <param name="entity">The entity to add.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Adds a range of entities to the repository.
    ///     <para>
    ///         The values are only saved when
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> is called.
    ///     </para>
    /// </summary>
    /// <param name="entities">The entities to add.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<IReadOnlyList<TEntity>> AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Removes an entity from the repository.
    ///     <para>
    ///         The values are only saved when
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> is called.
    ///     </para>
    /// </summary>
    /// <param name="entity">The entity to remove.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">When <paramref name="entity" /> is not tracked by EF.</exception>
    ValueTask<TEntity> RemoveAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Removes a range of entities from the repository.
    ///     <para>
    ///         The values are only saved when
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> is called.
    ///     </para>
    /// </summary>
    /// <param name="entities">The entities to remove.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">When any entry in <paramref name="entities" /> is not tracked by EF.</exception>
    ValueTask<IReadOnlyList<TEntity>> RemoveRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Updates an entity in the repository.
    ///     <para>
    ///         The values are only saved when
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> is called.
    ///     </para>
    /// </summary>
    /// <param name="entity">The entity to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">When <paramref name="entity" /> is not tracked by EF.</exception>
    ValueTask<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Updates a range of entities in the repository.
    ///     <para>
    ///         The values are only saved when
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> is called.
    ///     </para>
    /// </summary>
    /// <param name="entities">The entities to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">When any entry in <paramref name="entities" /> is not tracked by EF.</exception>
    ValueTask<IReadOnlyList<TEntity>> UpdateRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all entities in the repository.</summary>
    /// <param name="sortOrder">A string representing the orderings to apply.</param>
    /// <param name="asNoTracking">
    ///     If set to <see langword="true" />, the change tracker will not track the returned entities.
    ///     <para>
    ///         If you intend to make changes to the entities, use <see langword="false" /> to allow trigger to detect
    ///         changes. This is the default behavior of Entity Framework and also the default value of this parameter. If you
    ///         only need to read the data and not make changes, use <see langword="true" /> to improve performance.
    ///     </para>
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<TEntity>> GetAllAsync(
        OrderString? sortOrder = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}

/// <summary>Represents a repository.</summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <typeparam name="TKey">The type of the entities identifier.</typeparam>
public interface IRepository<TEntity, in TKey> : IRepository<TEntity>
    where TEntity : class, IEntity<TKey>
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>Gets an entity by its identifier.</summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="asNoTracking">
    ///     If set to <see langword="true" />, the change tracker will not track the returned entities.
    ///     <para>
    ///         If you intend to make changes to the entities, use <see langword="false" /> to allow trigger to detect
    ///         changes. This is the default behavior of Entity Framework and also the default value of this parameter. If you
    ///         only need to read the data and not make changes, use <see langword="true" /> to improve performance.
    ///     </para>
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<TEntity?> GetByIdAsync(TKey id, bool asNoTracking = false, CancellationToken cancellationToken = default);

    /// <summary>Gets entities by their identifiers.</summary>
    /// <param name="ids">The identifiers of the entities.</param>
    /// <param name="asNoTracking">
    ///     If set to <see langword="true" />, the change tracker will not track the returned entities.
    ///     <para>
    ///         If you intend to make changes to the entities, use <see langword="false" /> to allow trigger to detect
    ///         changes. This is the default behavior of Entity Framework and also the default value of this parameter. If you
    ///         only need to read the data and not make changes, use <see langword="true" /> to improve performance.
    ///     </para>
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<TEntity>> GetByIdsAsync(
        IEnumerable<TKey> ids,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
