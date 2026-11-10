using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the refit contract of the role to right assignment service endpoints.</summary>
[WithTags(nameof(AuthRights))]
public interface IAuthRoleRightServiceApi
{
    /// <summary>Adds a right to a role.</summary>
    /// <param name="authRoleId">The unique identifier of the role to grant the right to.</param>
    /// <param name="authRightId">The unique identifier of the right to grant.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.ByRoleIdAndRightId}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleRightDto>]
    Task<AuthRoleRightDto> AddAuthRightToAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a right from a role.</summary>
    /// <param name="authRoleId">The unique identifier of the role to revoke the right from.</param>
    /// <param name="authRightId">The unique identifier of the right to revoke.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.ByRoleIdAndRightId}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleRightDto>]
    Task<AuthRoleRightDto> RemoveAuthRightFromAuthRoleAsync(
        AuthRoleId authRoleId,
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the rights associated with the specified <paramref name="authRoleId" /> as composition.</summary>
    /// <param name="authRoleId">The unique identifier of the role to get the right composition for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.ByRoleIdComposition}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleRightComposition>]
    Task<AuthRoleRightComposition> GetAuthRightCompositionsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role right mappings.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The highest concurrency token of all role right mappings, or <see langword="null" /> when none exists.</returns>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.Rights.MaxConcurrencyTokenRoleRightMapping}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenRoleRightMappingAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token for role rights.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The highest concurrency token of all role rights, or <see langword="null" /> when none exists.</returns>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPrivate.RoleRights.Group}/{AuthRoutesPrivate.RoleRights.MaxConcurrencyToken}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenRoleRightsAsync(CancellationToken cancellationToken = default);
}
