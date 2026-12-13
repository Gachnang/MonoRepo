using Gachnang.Core.Entities;

namespace Gachnang.Core.Repositories;

/// <summary>Represents a repository for entity with <see cref="IHasConcurrencyToken" />.</summary>
public interface IConcurrencyTokenRepository<TEntity> : IRepository<TEntity>
    where TEntity : class, IHasConcurrencyToken
{
    /// <summary>
    ///     Gets the maximum <see cref="IHasConcurrencyToken.ConcurrencyToken" />.
    ///     <para>
    ///         The <see cref="IHasConcurrencyToken.ConcurrencyToken" /> will be greater when entity was created or updated
    ///         so it can be used to detect changes.
    ///     </para>
    ///     <para>Returns <see langword="null" /> if no entity exists.</para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default);
}
