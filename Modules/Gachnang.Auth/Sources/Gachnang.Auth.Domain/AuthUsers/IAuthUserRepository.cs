using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a repository for managing users in the authentication and authorization system.</summary>
public interface IAuthUserRepository : IHistoryRepository<AuthUser, Guid>,
    IPagedAndFilteredRepository<AuthUser, AuthUserRequest>,
    IConcurrencyTokenRepository<AuthUser>
{
    /// <summary>Gets a user by their normalized username.</summary>
    /// <param name="normalizedUserName">The normalized username of the user to retrieve.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUser?> GetByUserNameAsync(
        string normalizedUserName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a user by their normalized username with current unsaved changes.</summary>
    /// <param name="normalizedUserName">The normalized username of the user to retrieve.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUser?> GetByUserNameWithLocalChangesAsync(
        string normalizedUserName,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a user by their normalized email.</summary>
    /// <param name="normalizedEmail">The normalized email of the user to retrieve.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUser?> GetByEmailAsync(
        string normalizedEmail,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a user by their normalized email with current unsaved changes.</summary>
    /// <param name="normalizedEmail">The normalized email of the user to retrieve.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUser?> GetByEmailWithLocalChangesAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default);
}
