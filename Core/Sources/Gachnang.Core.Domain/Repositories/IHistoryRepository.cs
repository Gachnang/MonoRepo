using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;

namespace Gachnang.Core.Repositories;

/// <summary>Represents a repository for entity with <see cref="IHasHistory{TKey}" />.</summary>
/// <typeparam name="TEntity">The type of the entity with <see cref="IHasHistory{TKey}" />.</typeparam>
/// <typeparam name="TKey">The type of the entities identifier.</typeparam>
public interface IHistoryRepository<TEntity, TKey> : IRepository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>, IHasHistory<TKey>
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>Gets the history of a single entity.</summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="request">The request to get the paginated history of the entity.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesByIdAsync(
        TKey id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the history of all entities.</summary>
    /// <param name="request">The request to get the paginated history of the entity.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default);
}
