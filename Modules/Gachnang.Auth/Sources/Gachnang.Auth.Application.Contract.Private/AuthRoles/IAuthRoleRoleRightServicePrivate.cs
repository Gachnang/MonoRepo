using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents private service that manages role inheritance (role-to-role rights assignment).</summary>
public interface IAuthRoleRoleRightServicePrivate
{
    /// <summary>Adds an inheritance relationship between two roles to inherit rights.</summary>
    /// <param name="parentAuthRoleId">The identifier of the parent role from which the rights will be inherited.</param>
    /// <param name="childAuthRoleId">
    ///     The identifier of the child role to which the rights of the parent role will be
    ///     inherited.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByRoleIds}")]
    Task<Result<AuthRoleRoleRightDto, Problem>> AddAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes an inheritance relationship between two roles.</summary>
    /// <param name="parentAuthRoleId">The identifier of the parent role from which the rights will be inherited.</param>
    /// <param name="childAuthRoleId">
    ///     The identifier of the child role to which the rights of the parent role will be
    ///     inherited.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByRoleIds}")]
    Task<Result<AuthRoleRoleRightDto, Problem>> DeleteAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the inheritance relationship between two roles.</summary>
    /// <param name="parentAuthRoleId">The identifier of the parent role from which the rights will be inherited.</param>
    /// <param name="childAuthRoleId">
    ///     The identifier of the child role to which the rights of the parent role will be
    ///     inherited.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByRoleIds}")]
    Task<Result<AuthRoleRoleRightDto, Problem>> GetAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the direct children inheritance relationships for a parent role.</summary>
    /// <param name="parentAuthRoleId">The identifier of the parent role from which the rights will be inherited.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByParentRoleId}")]
    Task<Result<IReadOnlyList<AuthRoleRoleRightDto>, Problem>> GetAuthRoleRoleRightByParentAsync(
        AuthRoleId parentAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the direct parents inheritance relationships for a child role.</summary>
    /// <param name="childAuthRoleId">
    ///     The identifier of the child role to which the rights of the parent role will be
    ///     inherited.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByChildRoleId}")]
    Task<Result<IReadOnlyList<AuthRoleRoleRightDto>, Problem>> GetAuthRoleRoleRightByChildAsync(
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role role rights.</summary>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.MaxConcurrencyToken}")]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRoleRightsAsync(
        CancellationToken cancellationToken = default);
}