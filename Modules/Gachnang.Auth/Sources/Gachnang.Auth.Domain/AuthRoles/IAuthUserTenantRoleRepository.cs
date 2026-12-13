using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Represents a repository for managing user-tenant-role association between a user-tenant association and a
///     role.
/// </summary>
public interface IAuthUserTenantRoleRepository : IHistoryRepository<AuthUserTenantRole, AuthUserTenantRoleId>,
    IConcurrencyTokenRepository<AuthUserTenantRole>
{
    /// <summary>Gets a list of user-tenant-roles by the specified <paramref name="userId" />.</summary>
    /// <param name="userId">The identifier of the user whose user-tenant-role associations are to be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenantRole>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-tenant-roles by the specified <paramref name="tenantId" />.</summary>
    /// <param name="tenantId">The identifier of the tenant whose user-tenant-roles associations are to be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenantRole>> GetByTenantIdAsync(
        Guid tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-tenant-role associations by the specified <paramref name="userTenantId" />.</summary>
    /// <param name="userTenantId">The identifier of the user-tenant association.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenantRole>> GetByUserTenantIdAsync(
        AuthUserTenantId userTenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user-tenant-role associations by the specified <paramref name="userTenantId" /> with current
    ///     unsaved changes.
    /// </summary>
    /// <param name="userTenantId">The identifier of the user-tenant association.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenantRole>> GetByUserTenantIdWithLocalChangesAsync(
        AuthUserTenantId userTenantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a single user-tenant-role association by the specified <paramref name="userTenantId" /> and
    ///     <paramref name="roleId" />.
    /// </summary>
    /// <param name="userTenantId">
    ///     The identifier of the user-tenant association whose user-tenant-role association are to be
    ///     retrieved.
    /// </param>
    /// <param name="roleId">The identifier of the role associated with the user-tenant-role association are to be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserTenantRole?> GetByUserTenantIdAndRoleIdAsync(
        AuthUserTenantId userTenantId,
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a single user-tenant-role association by the specified <paramref name="userTenantId" /> and
    ///     <paramref name="roleId" /> with current unsaved changes.
    /// </summary>
    /// <param name="userTenantId">
    ///     The identifier of the user-tenant association whose user-tenant-role association are to be
    ///     retrieved.
    /// </param>
    /// <param name="roleId">The identifier of the role associated with the user-tenant-role association are to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserTenantRole?> GetByUserTenantIdAndRoleIdWithLocalChangesAsync(
        AuthUserTenantId userTenantId,
        Guid roleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-tenant-role associations by the specified <paramref name="roleId" />.</summary>
    /// <param name="roleId">The identifier of the role whose user-tenant-role associations are to be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A list of user-tenant-role associations.</returns>
    Task<IReadOnlyList<AuthUserTenantRole>> GetByRoleIdAsync(
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user-tenant-role associations by the specified <paramref name="roleId" /> with current unsaved
    ///     changes.
    /// </summary>
    /// <param name="roleId">The identifier of the role whose user-tenant-role associations are to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A list of user-tenant-role associations.</returns>
    Task<IReadOnlyList<AuthUserTenantRole>> GetByRoleIdWithLocalChangesAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);
}
