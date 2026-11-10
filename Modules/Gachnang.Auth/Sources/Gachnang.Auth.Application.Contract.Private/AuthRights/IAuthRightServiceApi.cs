using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Api;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Refit;

namespace Gachnang.Auth.AuthRights;

/// <summary>API interface for <see cref="IAuthRightServicePrivate" /> endpoints.</summary>
[WithTags(nameof(AuthRights))]
public interface IAuthRightServiceApi
{
    /// <summary>Gets the names of all rights granted to the authenticated user.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The distinct right names of the current user, empty when the user holds no right.</returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPublic.Rights.GetCurrentUsersRights}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlySet<string>>]
    Task<IReadOnlySet<string>> GetCurrentUserRightsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over the rights of the authenticated user.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     The highest concurrency token of the rights granted to the current user, or <see langword="null" /> when none
    ///     exists.
    /// </returns>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPublic.Rights.GetMaxConcurrencyTokenCurrentUsersRights}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenCurrentUserRightsAsync(CancellationToken cancellationToken = default);

    /// <summary>Checks whether a right with the given name exists.</summary>
    /// <param name="rightName">The name of the right to look up.</param>
    /// <param name="excludedRightId">The id of a right ignored by the check, typically the right being updated.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     <see langword="true" /> if a right with the given name exists; otherwise <see langword="false" />.
    /// </returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ExistsRightWithName}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ExistsAuthRightWithNameAsync(
        string rightName,
        AuthRightId? excludedRightId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing right.</summary>
    /// <param name="authRightId">The unique identifier of the right to update.</param>
    /// <param name="dto">The data of the right to apply.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRightDto>]
    Task<AuthRightDto> UpdateAuthRightAsync(
        AuthRightId authRightId,
        [Body(BodySerializationMethod.Serialized)] AuthRightUpdateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new right.</summary>
    /// <param name="dto">The data of the right to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRightDto>(201)]
    Task<AuthRightDto> CreateAuthRightAsync(
        [Body(BodySerializationMethod.Serialized)] AuthRightCreateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes an existing right by its unique identifier.</summary>
    /// <param name="authRightId">The unique identifier of the right to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRightDto>]
    Task<AuthRightDto> DeleteAuthRightAsync(AuthRightId authRightId, CancellationToken cancellationToken = default);

    /// <summary>Gets a single right by its unique identifier.</summary>
    /// <param name="authRightId">The unique identifier of the right to read.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRightDto>]
    Task<AuthRightDto> GetAuthRightByIdAsync(AuthRightId authRightId, CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of the changes made to a right.</summary>
    /// <param name="authRightId">The unique identifier of the right whose history is read.</param>
    /// <param name="request">The request to page the history entries.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.History}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<IHistoryEntry<AuthRightId>>>]
    Task<PagedResult<IHistoryEntry<AuthRightId>>> GetAuthRightHistoryAsync(
        AuthRightId authRightId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a single right by its name.</summary>
    /// <param name="rightName">The unique name of the right to read.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ByRightName}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRightDto>]
    Task<AuthRightDto> GetAuthRightByNameAsync(string rightName, CancellationToken cancellationToken = default);

    /// <summary>Gets all rights granted to the role with the given name.</summary>
    /// <param name="authRoleName">The unique name of the role whose rights are read.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ByRoleName}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthRightDto>>]
    Task<IReadOnlyList<AuthRightDto>> GetAuthRightMappingsByRoleNameAsync(
        string authRoleName,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the assignments between a role and its rights.</summary>
    /// <param name="authRoleId">The unique identifier of the role whose right assignments are read.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The <see cref="AuthRoleRightDto" /> entries linking the role to each granted right.</returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.ByRoleId}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthRoleRightDto>>]
    Task<IReadOnlyList<AuthRoleRightDto>> GetAuthRightsByRoleIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of rights.</summary>
    /// <param name="request">
    ///     The request to filter and page the rights; all rights are listed when <see langword="null" />.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthRightDto>>]
    Task<PagedResult<AuthRightDto>> GetAuthRightsAsync(
        AuthRightRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all rights.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The highest concurrency token of all rights, or <see langword="null" /> when no right exists.</returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPrivate.Rights.MaxConcurrencyToken}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenRightsAsync(CancellationToken cancellationToken = default);
}