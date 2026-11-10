using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the refit contract of role inheritance (role-to-role rights assignment) endpoints.</summary>
[WithTags(nameof(AuthRoles))]
public interface IAuthRoleRoleRightServiceApi
{
    /// <summary>Adds an inheritance relationship between two roles to inherit rights.</summary>
    /// <param name="parentAuthRoleId">The unique identifier of the role the rights are inherited from.</param>
    /// <param name="childAuthRoleId">The unique identifier of the role inheriting the rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByRoleIds}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleRoleRightDto>]
    Task<AuthRoleRoleRightDto> AddAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes an inheritance relationship between two roles.</summary>
    /// <param name="parentAuthRoleId">The unique identifier of the role the rights are inherited from.</param>
    /// <param name="childAuthRoleId">The unique identifier of the role inheriting the rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByRoleIds}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleRoleRightDto>]
    Task<AuthRoleRoleRightDto> DeleteAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the inheritance relationship between two roles.</summary>
    /// <param name="parentAuthRoleId">The unique identifier of the role the rights are inherited from.</param>
    /// <param name="childAuthRoleId">The unique identifier of the role inheriting the rights.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByRoleIds}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleRoleRightDto>]
    Task<AuthRoleRoleRightDto> GetAuthRoleRoleRightAsync(
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the direct children inheritance relationships for a parent role.</summary>
    /// <param name="parentAuthRoleId">The unique identifier of the parent role to get the inheritors for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByParentRoleId}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthRoleRoleRightDto>>]
    Task<IReadOnlyList<AuthRoleRoleRightDto>> GetAuthRoleRoleRightByParentAsync(
        AuthRoleId parentAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the direct parents inheritance relationships for a child role.</summary>
    /// <param name="childAuthRoleId">The unique identifier of the child role to get its inherited roles for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.ByChildRoleId}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthRoleRoleRightDto>>]
    Task<IReadOnlyList<AuthRoleRoleRightDto>> GetAuthRoleRoleRightByChildAsync(
        AuthRoleId childAuthRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role role rights.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The highest concurrency token of all role role rights, or <see langword="null" /> when none exists.</returns>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRoleRights.Group}/{AuthRoutesPrivate.RoleRoleRights.MaxConcurrencyToken}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenRoleRoleRightsAsync(CancellationToken cancellationToken = default);
}
