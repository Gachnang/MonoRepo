using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents private service that manages the assignment of rights to roles.</summary>
public interface IAuthRoleRightServicePrivate
{
    /// <summary>Adds a right to a role.</summary>
    /// <param name="authRoleId">The identifier of the role to which the right will be added.</param>
    /// <param name="authRightId">The identifier of the right to be added to the role.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.ByRoleIdAndRightId}")]
    Task<Result<AuthRoleRightDto, Problem>> AddAuthRightToAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a right from a role.</summary>
    /// <param name="authRoleId">The identifier of the role from which the right will be removed.</param>
    /// <param name="authRightId">The identifier of the right to be removed from the role.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.ByRoleIdAndRightId}")]
    Task<Result<AuthRoleRightDto, Problem>> RemoveAuthRightFromAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the authentication rights directly assigned to the single role with the specified
    ///     <paramref name="authRoleId" />.
    /// </summary>
    /// <param name="authRoleId">The identifier of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ByRoleId}")]
    Task<Result<IReadOnlyList<AuthRoleRightDto>, Problem>> GetAuthRightsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the authentication rights by multiple roles with the specified <paramref name="authRoleNames" />.</summary>
    /// <param name="authRoleNames">The collection of normalized names of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ByRoleName}")]
    Task<Result<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>, Problem>> GetAuthRightsByRoleNamesAsync(
        IReadOnlyList<string> authRoleNames,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the mappings of authentication rights by a single role with the specified
    ///     <paramref name="authRoleName" />.
    /// </summary>
    /// <param name="authRoleName">The normalized name of the role to be retrieved its associated rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ByRoleName}")]
    Task<Result<IReadOnlyList<AuthRightDto>, Problem>> GetAuthRightMappingsByRoleNameAsync(
        string authRoleName,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the rights associated with the specified <paramref name="authRoleId" /> as composition.</summary>
    /// <param name="authRoleId">The identifier of the role whose rights should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.ByRoleIdComposition}")]
    Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role right mappings.</summary>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.MaxConcurrencyToken}")]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role rights.</summary>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/max-concurrency-token-roles")]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(CancellationToken cancellationToken = default);
}