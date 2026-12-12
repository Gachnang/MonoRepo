using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

/// <summary>
///     Represents repository to manage the mapped and resolved relation between role and right.
///     <para>
///         A Role can have rights inherited from other roles (<see cref="AuthRoleRoleRight" />) or directly assigned to
///         it (<see cref="AuthRoleRight" />). The entity <see cref="AuthRoleRightMapping" /> represents the resolved
///         mapping between a role and a right for faster access and querying.
///     </para>
/// </summary>
public interface IAuthRoleRightMappingRepository : IRepository<AuthRoleRightMapping, AuthRoleRightMappingId>,
    IConcurrencyTokenRepository<AuthRoleRightMapping>
{
    /// <summary>Get the mapping with the specified <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRightMapping>> GetByRoleIdAsync(
        Guid authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Get the mapping with the specified <paramref name="authRoleId" /> with current unsaved changes.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRightMapping>> GetByRoleIdWithLocalChangesAsync(
        Guid authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Get the mapping with the specified <paramref name="authRightId" />.</summary>
    /// <param name="authRightId">The identifier of the right whose roles should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRightMapping>> GetByRightIdAsync(
        AuthRightId authRightId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Get rights of the mapping with the specified <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRight>> GetRightsByRoleIdAsync(
        Guid authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Get rights of the mapping with the specified <paramref name="authRoleIds" />.</summary>
    /// <param name="authRoleIds">The collection of identifiers of the roles whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRight>> GetRightsByRoleIdsAsync(
        IReadOnlyList<Guid> authRoleIds,
        CancellationToken cancellationToken = default);

    /// <summary>Get rights of the mapping with the specified <paramref name="normalizedRoleName" />.</summary>
    /// <param name="normalizedRoleName">The normalized name of the role whose rights should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRight>> GetRightsByRoleNameAsync(
        string normalizedRoleName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Get roles of the mapping with the specified <paramref name="authRightId" />.</summary>
    /// <param name="authRightId">The identifier of the right whose roles should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRole>> GetRightsByRightIdAsync(
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);
}
