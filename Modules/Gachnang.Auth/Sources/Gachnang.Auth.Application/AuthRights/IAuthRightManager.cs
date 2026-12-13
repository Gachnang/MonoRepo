using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines a manager for handling right operations in the authentication system.</summary>
public interface IAuthRightManager
{
    // Result<IReadOnlyList<AuthRightDto>, Problem>
    /// <summary>Gets the value indicating if a role with the defined <paramref name="rightName" /> already exists.</summary>
    /// <param name="rightName">The <see cref="IAuthRight.RightName" /> to search for.</param>
    /// <param name="excludedRightId">The identification of the right to exclude from the search.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<bool, Problem>> ExistsAuthRightWithNameAsync(
        string rightName,
        AuthRightId? excludedRightId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new authentication right.</summary>
    /// <param name="authRight">The authentication right to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Result<AuthRight, Problem>> UpdateAuthRightAsync(
        AuthRight authRight,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new authentication right.</summary>
    /// <param name="authRight">The authentication right to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Result<AuthRight, Problem>> CreateAuthRightAsync(
        AuthRight authRight,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the authentication right.</summary>
    /// <param name="authRight">The authentication right to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Result<AuthRight, Problem>> DeleteAuthRightAsync(
        AuthRight authRight,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the authentication right with the specified identifier <paramref name="authRightId" />.</summary>
    /// <param name="authRightId">The unique identifier of the right to be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<AuthRight, Problem>> GetAuthRightByIdAsync(
        AuthRightId authRightId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the history of the authentication right with the specified identifier <paramref name="authRightId" />.</summary>
    /// <param name="authRightId">The unique identifier of the right to retrieve its history.</param>
    /// <param name="request">The request to get the paginated history of the entity.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<PagedResult<IHistoryEntry<AuthRightId>>, Problem>> GetAuthRightHistoryAsync(
        AuthRightId authRightId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the authentication right with the specified <see cref="AuthRightDto.RightName" />.</summary>
    /// <param name="rightName">The <see cref="AuthRightDto.RightName" />.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<AuthRight, Problem>> GetAuthRightByNameAsync(
        string rightName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the authentication right with the specified <see cref="AuthRightDto.RightName" />.</summary>
    /// <param name="rightNames">The collection of <see cref="AuthRightDto.RightName" />s.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<IReadOnlyList<AuthRight>, Problem>> GetAuthRightByNamesAsync(
        IEnumerable<string> rightNames,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the mappings of authentication rights by a single role with the specified <paramref name="authRoleName" />.
    ///     <para>
    ///         Mappings are the resolved rights of the specified role, but the right itself could come from another parent
    ///         role.
    ///     </para>
    /// </summary>
    /// <param name="authRoleName">The normalized name of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<IReadOnlyList<AuthRight>, Problem>> GetAuthRightMappingsByRoleNameAsync(
        string authRoleName,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the authentication rights directly assigned to the single role with the specified
    ///     <paramref name="authRoleId" />.
    ///     <para>Does not  get the effective rights! See Mappings <see cref="GetAuthRightMappingsByRoleNameAsync" />.</para>
    ///     <para>
    ///         Reads the state of the current unit of work: an assignment that is added or removed there but not committed
    ///         yet is contained, a caller sees its own unsaved writes.
    ///     </para>
    /// </summary>
    /// <param name="authRoleId">The identifier of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<IReadOnlyList<AuthRoleRight>, Problem>> GetAuthRightsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of authentication right.</summary>
    /// <param name="request">The request to filter and page the authentication rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<PagedResult<AuthRight>, Problem>> GetAuthRightsAsync(
        AuthRightRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Adds a right to a role. The re-computation of the affected mappings runs on the state of the current unit of
    ///     work, so it must be called inside the transaction that also commits the assignment.
    /// </summary>
    /// <param name="authRoleId">The identifier of the role to which the right will be added.</param>
    /// <param name="authRightId">The identifier of the right to be added to the role.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<AuthRoleRight, Problem>> AddAuthRightToAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Removes a right from a role. The re-computation of the affected mappings runs on the state of the current unit
    ///     of work, so it must be called inside the transaction that also commits the removal.
    /// </summary>
    /// <param name="authRoleId">The identifier of the role from which the right will be removed.</param>
    /// <param name="authRightId">The identifier of the right to be removed from the role.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<AuthRoleRight, Problem>> RemoveAuthRightFromAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Get the rights associated with the specified <paramref name="authRoleId" /> as composition.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the maximum <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> for RoleRightMapping.
    ///     <para>
    ///         The <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> will be the last time (Ticks
    ///         of UTC to not get influenced by timezone) this entity was created or updated so it can be used to detect
    ///         changes.
    ///     </para>
    ///     <para>The mapping changes when a right is assigned or removed from a role.</para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token value for the current user's rights.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenCurrentUserRightsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the maximum <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> for Rights.
    ///     <para>
    ///         The <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> will be the last time (Ticks
    ///         of UTC to not get influenced by timezone) this entity was created or updated so it can be used to detect
    ///         changes.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRightsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the maximum <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> for RoleRights.
    ///     <para>
    ///         The <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> will be the last time (Ticks
    ///         of UTC to not get influenced by timezone) this entity was created or updated so it can be used to detect
    ///         changes.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Validates and repairs all resolved role-right mappings.
    ///     <para>
    ///         Re-computes the effective rights of every role (considering inheritance and direct rights), detects obsolete
    ///         mappings and missing mappings, and applies the minimal set of changes.
    ///     </para>
    ///     <para>Handles cyclic role inheritance gracefully by stopping traversal on detected cycles.</para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<(List<AuthRoleRightMapping> Added, List<AuthRoleRightMapping> Removed)>
        ValidateAndUpdateAuthRightMappingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Re-computes and syncs the materialized role-right mappings for a single role, including rights inherited from
    ///     parent roles, and propagates the change to all child roles.
    ///     <para>
    ///         Computes from the state of the current unit of work: uncommitted assignments and inheritance edges are part
    ///         of the result, so call it inside the transaction that changes them, never on its own.
    ///     </para>
    /// </summary>
    /// <param name="authRoleId">The role whose direct or inherited rights changed.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Problem?> UpdateChangedRightsOnRoleAsync(AuthRoleId authRoleId, CancellationToken cancellationToken = default);
}
