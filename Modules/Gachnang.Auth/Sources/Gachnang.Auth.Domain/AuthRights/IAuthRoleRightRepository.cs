using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents a repository for managing rights associated with roles in the authentication system.</summary>
public interface IAuthRoleRightRepository : IHistoryRepository<AuthRoleRight, AuthRoleRightId>,
    IConcurrencyTokenRepository<AuthRoleRight>
{
    /// <summary>Get the Role-Right-Association with the specified <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRight>> GetByRoleIdAsync(
        Guid authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Get the Role-Right-Association with the specified <paramref name="authRightId" />.</summary>
    /// <param name="authRightId">The identifier of the right whose roles should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRight>> GetByRightIdAsync(
        AuthRightId authRightId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Get the Role-Right-Association with the specified <paramref name="authRoleId" /> with current unsaved changes.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRight>> GetByRoleIdWithLocalChangesAsync(
        Guid authRoleId,
        CancellationToken cancellationToken);

    /// <summary>
    ///     Get the Role-Right-Association with the specified <paramref name="authRightId" /> and
    ///     <paramref name="authRoleId" />.
    /// </summary>
    /// <param name="authRightId">The identifier of the right whose roles should be retrieved.</param>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<AuthRoleRight?> GetByRightIdAndRoleIdAsync(
        AuthRightId authRightId,
        AuthRoleId authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Get the Role-Right-Association with the specified <paramref name="authRoleIds" /> with current unsaved
    ///     changes.
    /// </summary>
    /// <param name="authRoleIds">The identifiers of the roles whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRight>> GetByRoleIdWithLocalChangesAsync(
        List<Guid> authRoleIds,
        CancellationToken cancellationToken = default);
}
