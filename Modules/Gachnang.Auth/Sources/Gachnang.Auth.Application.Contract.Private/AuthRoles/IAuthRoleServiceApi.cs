using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the refit contract of the role service endpoints.</summary>
[WithTags(nameof(AuthRoles))]
public interface IAuthRoleServiceApi
{
    /// <summary>Gets the maximum concurrency token over all roles.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The highest concurrency token of all roles, or <see langword="null" /> when no role exists.</returns>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPublic.Roles.MaxConcurrencyTokenRoles}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of public authentication roles.</summary>
    /// <param name="request">The request to filter and page the authentication roles.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthRoleDto>>]
    Task<PagedResult<AuthRoleDto>> GetAuthRolesAsync(
        AuthRoleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of private authentication roles.</summary>
    /// <param name="request">The request to filter and page the authentication roles.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.RolesPrivate}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthRoleDto>>]
    Task<PagedResult<AuthRoleDto>> GetAuthRolesPrivateAsync(
        AuthRolePrivateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an authentication role.</summary>
    /// <param name="authRoleId">The unique identifier of the role to update.</param>
    /// <param name="dto">The data of the role to apply.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleDto>]
    Task<AuthRoleDto> UpdateAuthRoleAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] AuthRoleUpdateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new authentication role.</summary>
    /// <param name="dto">The data of the role to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleDto>(201)]
    Task<AuthRoleDto> CreateAuthRoleAsync(
        [Body(BodySerializationMethod.Serialized)] AuthRoleCreateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleDto>]
    Task<AuthRoleDto> DeleteAuthRoleAsync(AuthRoleId authRoleId, CancellationToken cancellationToken = default);

    /// <summary>Updates the translation of a role for its culture.</summary>
    /// <param name="authRoleId">The unique identifier of the role owning the translation.</param>
    /// <param name="authRoleTranslationId">The unique identifier of the translation to update.</param>
    /// <param name="dto">The data of the role translation to apply.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.TranslationsById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleTranslationDto>]
    Task<AuthRoleTranslationDto> UpdateAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        [Body(BodySerializationMethod.Serialized)] AuthRoleTranslationUpdateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new translation for the role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role to create a translation for.</param>
    /// <param name="dto">The data of the role translation to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.Translations}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleTranslationDto>(201)]
    Task<AuthRoleTranslationDto> CreateAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] AuthRoleTranslationCreateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the translation of a role with the specified identifier <paramref name="authRoleTranslationId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role owning the translation.</param>
    /// <param name="authRoleTranslationId">The unique identifier of the translation to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.TranslationsById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleTranslationDto>]
    Task<AuthRoleTranslationDto> DeleteAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role to retrieve.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleDto>]
    Task<AuthRoleDto> GetAuthRoleByIdAsync(AuthRoleId authRoleId, CancellationToken cancellationToken = default);

    /// <summary>Gets the translations of the role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role whose translations are retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.Translations}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthRoleTranslationDto>>]
    Task<IReadOnlyList<AuthRoleTranslationDto>> GetAuthRoleTranslationsAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of authentication roles with their translations.</summary>
    /// <param name="request">The request to filter and page the authentication roles.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.WithTranslation}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthRoleWithTranslationsDto>>]
    Task<PagedResult<AuthRoleWithTranslationsDto>> GetAuthRolesWithTranslationsAsync(
        AuthRolePrivateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a role with the given name exists, optionally excluding one id.</summary>
    /// <param name="roleName">The name of the role to check.</param>
    /// <param name="excludedRoleId">The id of a role to exclude from the check, if any.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if a role with the given name exists; otherwise <see langword="false"/>.</returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.ExistsRoleWithName}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ExistsAuthRoleWithNameAsync(
        string roleName,
        AuthRoleId? excludedRoleId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a claim to the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role the claim belongs to.</param>
    /// <param name="claim">The claim to add.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.Claims}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleDto>(201)]
    Task<AuthRoleDto> AddAuthRoleClaimAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the claim matching type and value of <paramref name="claim" /> from the role.</summary>
    /// <param name="authRoleId">The unique identifier of the role the claim belongs to.</param>
    /// <param name="claim">The claim to remove; type and value identify the claim.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.Claims}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthRoleDto>]
    Task<AuthRoleDto> RemoveAuthRoleClaimAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the claims of the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role whose claims are retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Roles.Group}/{AuthRoutesPrivate.Roles.Claims}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<ClaimDto>>]
    Task<IReadOnlyList<ClaimDto>> GetAuthRoleClaimsAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);
}
