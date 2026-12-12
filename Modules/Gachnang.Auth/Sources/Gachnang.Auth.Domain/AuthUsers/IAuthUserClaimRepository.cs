using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a repository for managing user claims in the authentication and authorization system.</summary>
public interface IAuthUserClaimRepository : IHistoryRepository<AuthUserClaim, int>,
    IConcurrencyTokenRepository<AuthUserClaim>
{
    /// <summary>Gets a list of user claims for the specified  <paramref name="userId" />.</summary>
    /// <param name="userId">The identifier of the user whose claims should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserClaim>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user claims by the specified <paramref name="userId" /> with current unsaved changes.
    ///     <para>
    ///         Identity stores save changes instantly by default, this method is meant to be used in our implementation of
    ///         the stores. Better keep track of your changes than retrieving it again from the database.
    ///     </para>
    /// </summary>
    /// <param name="userId">The identifier of the user whose claims should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserClaim>> GetByUserIdWithLocalChangesAsync(
        Guid userId,
        CancellationToken cancellationToken);

    /// <summary>Gets a list of defines claims for a user per type.</summary>
    /// <param name="userId">The identifier of the user whose claims should be retrieved.</param>
    /// <param name="claimType">The claim type.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserClaim>> GetByUserIdAndClaimTypeAsync(
        Guid userId,
        string claimType,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of defined claims for a user per type with current unsaved changes.
    ///     <para>
    ///         Identity stores save changes instantly by default, this method is meant to be used in our implementation of
    ///         the stores. Better keep track of your changes than retrieving it again from the database.
    ///     </para>
    /// </summary>
    /// <param name="userId">The identifier of the user whose claims should be retrieved.</param>
    /// <param name="claimType">The claim type.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserClaim>> GetByUserIdAndClaimTypeWithLocalChangesAsync(
        Guid userId,
        string claimType,
        CancellationToken cancellationToken);
}
