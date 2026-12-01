using Microsoft.Extensions.Logging;
using Gachnang.Core.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;

namespace Gachnang.Core.Repositories;

/// <summary>
///     Implements the history reads of <see cref="IHistoryRepository{TEntity,TKey}" /> for an entity with
///     <see cref="IHasHistory{TKey}" />, so a module repository does not have to delegate them itself.
///     <para>
///         Like <see cref="Repository{TDbContext,TEntity,TKey}" /> this repository is not thread safe.
///     </para>
/// </summary>
/// <typeparam name="TDbContext">The type of the database context.</typeparam>
/// <typeparam name="TEntity">The type of the entity with <see cref="IHasHistory{TKey}" />.</typeparam>
/// <typeparam name="TKey">The type of the <typeparamref name="TEntity" /> identifier.</typeparam>
public abstract class HistoryRepository<TDbContext, TEntity, TKey> : Repository<TDbContext, TEntity, TKey>,
    IHistoryRepository<TEntity, TKey>
    where TDbContext : GachnangDbContext
    where TEntity : class, IEntity<TKey>, IHasHistory<TKey>
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>Initializes a new instance of the <see cref="HistoryRepository{TDbContext, TEntity, TKey}" /> class.</summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="logger">The logger.</param>
    protected HistoryRepository(TDbContext dbContext, ILogger<Repository<TDbContext, TEntity, TKey>>? logger = null)
        : base(dbContext, logger)
    {
    }

    /// <inheritdoc />
    public virtual Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesByIdAsync(
        TKey id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesByIdAsync<TEntity, TKey>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public virtual Task<PagedResult<IHistoryEntry<TKey>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesAsync<TEntity, TKey>(request, cancellationToken);
    }
}