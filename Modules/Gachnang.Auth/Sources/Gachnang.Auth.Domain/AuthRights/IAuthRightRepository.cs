using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents a repository for managing <see cref="AuthRight" /> entities.</summary>
public interface IAuthRightRepository : IHistoryRepository<AuthRight, AuthRightId>,
    IPagedAndFilteredRepository<AuthRight, AuthRightRequest>,
    IConcurrencyTokenRepository<AuthRight>
{
    /// <summary>Gets an entity by its identifier with current unsaved changes.</summary>
    /// <param name="id">The identifier of the entity.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthRight?> GetByIdWithLocalChangesAsync(AuthRightId id, CancellationToken cancellationToken = default);

    /// <summary>Gets a right by its <see cref="AuthRight.NormalizedRightName" />.</summary>
    /// <remarks>
    ///     This method performs a case-insensitive search for the right name. If no matching right is found, the method
    ///     returns <see langword="null" />.
    /// </remarks>
    /// <param name="normalizedRightName">
    ///     The normalized name of the right to retrieve.
    ///     <para>Use <see cref="Core.Common.ILookupNormalizer" /> to normalize.</para>
    /// </param>
    /// <param name="excludedRightId">The identification of the right to exclude from the search.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthRight?> GetByRightNameAsync(
        string normalizedRightName,
        AuthRightId? excludedRightId = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets rights by their <see cref="AuthRight.NormalizedRightName" />s.</summary>
    /// <remarks>This method performs a case-insensitive search for the right name.</remarks>
    /// <param name="normalizedRightNames">The normalized name of the right to retrieve.
    ///     <para>Use <see cref="Core.Common.ILookupNormalizer" /> to normalize.</para>
    /// </param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRight>> GetByRightNamesAsync(
        IReadOnlyList<string> normalizedRightNames,
        bool asNoTracking,
        CancellationToken cancellationToken);
}
