using Gachnang.Core.Pagination;

namespace Gachnang.Core.Repositories;

/// <summary>Represents a repository that can filter and page entities.</summary>
/// <typeparam name="TEntity">The type of the entity this repository works with.</typeparam>
/// <typeparam name="TRequest">
///     The type of the request to filter and page the entities.
///     <para>
///         Must be a subclass of <see cref="PagedRequest" /> and not have complex properties to allow using it for URL
///         query parameters.
///     </para>
/// </typeparam>
public interface IPagedAndFilteredRepository<TEntity, in TRequest> : IRepository<TEntity>
    where TEntity : class
    where TRequest : PagedRequest
{
    /// <summary>Gets a paged list of entities.</summary>
    /// <param name="request">The request to filter and page the entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<PagedResult<TEntity>> GetPagedListAsync(
        TRequest? request = null,
        CancellationToken cancellationToken = default);
}
