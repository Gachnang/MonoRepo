using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a repository for managing user-role association in the authentication system.</summary>
public interface IAuthUserRoleRepository : IHistoryRepository<AuthUserRole, Guid>,
    IConcurrencyTokenRepository<AuthUserRole>
{
    /// <summary>Gets a list of user-role association by the specified <paramref name="userId" />.</summary>
    /// <param name="userId">The identifier of the user whose role associations should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserRole>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-role association by the specified <paramref name="roleId" />.</summary>
    /// <param name="roleId">The identifier of the role whose user associations should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserRole>> GetByRoleIdAsync(
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-role association by the specified <paramref name="roleId" /> with current unsaved changes.</summary>
    /// <param name="roleId">The identifier of the role whose user associations should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserRole>> GetByRoleIdWithLocalChangesAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user-role association by the specified <paramref name="userId" /> and
    ///     <paramref name="roleId" />.
    /// </summary>
    /// <param name="userId">The identifier of the user whose role association should be retrieved.</param>
    /// <param name="roleId">The identifier of the role whose user association should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserRole?> GetByUserIdAndRoleIdAsync(
        Guid userId,
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user-role association by the specified <paramref name="userId" /> and
    ///     <paramref name="roleId" /> with current unsaved changes.
    /// </summary>
    /// <param name="userId">The identifier of the user whose role association should be retrieved.</param>
    /// <param name="roleId">The identifier of the role whose user association should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserRole?> GetByUserIdAndRoleIdWithLocalChangesAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-role association by the specified <paramref name="userId" />.</summary>
    /// <param name="userId">The identifier of the user whose role associations should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRole>> GetRolesByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-role association by the specified <paramref name="userId" /> with current unsaved changes.</summary>
    /// <param name="userId">The identifier of the user whose role associations should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRole>> GetRolesByUserIdWithLocalChangesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the roles of multiple users in one round trip, as user and role pairs. Reads the database only, changes
    ///     still held by the change tracker are not merged.
    /// </summary>
    /// <param name="userIds">The identifiers of the users whose roles should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<(Guid UserId, AuthRole Role)>> GetRolesByUserIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
