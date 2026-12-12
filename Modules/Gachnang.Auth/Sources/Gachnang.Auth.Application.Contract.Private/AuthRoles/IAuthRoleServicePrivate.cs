using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents public service that manages authentication roles.</summary>
[WithTags(nameof(AuthRoles))]
public interface IAuthRoleServicePrivate : IAuthRoleServicePublic
{
    /// <summary>Gets a paged list of authentication role.</summary>
    /// <param name="request">The request to filter and page the authentication roles.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/private")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<AuthRoleDto>>]
    Task<Result<PagedResult<AuthRoleDto>, Problem>> GetAuthRolesPrivateAsync(
        AuthRolePrivateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Updates authentication role.</summary>
    /// <param name="authRoleId">The unique identifier of the role to update.</param>
    /// <param name="authRoleUpdateDto">The data transfer object containing the information of the role to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{GroupName}/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleDto>]
    Task<Result<AuthRoleDto, Problem>> UpdateAuthRoleAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] AuthRoleUpdateDto authRoleUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new authentication role.</summary>
    /// <param name="authRoleCreateDto">The data transfer object containing the information of the role to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleDto>(201)]
    Task<Result<AuthRoleDto, Problem>> CreateAuthRoleAsync(
        [Body(BodySerializationMethod.Serialized)] AuthRoleCreateDto authRoleCreateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{GroupName}/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleDto>]
    Task<Result<AuthRoleDto, Problem>> DeleteAuthRoleAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Updates the translation for role with the specified identifier <paramref name="authRoleId" /> and
    ///     <see name="AuthRoleTranslationUpdateDto.CultureCode" />.
    /// </summary>
    /// <param name="authRoleId">The unique identifier of the authentication role to update.</param>
    /// <param name="authRoleTranslationId">The unique identifier of the roles translation.</param>
    /// <param name="authRoleTranslationUpdateDto">
    ///     >The data transfer object containing the information of the role translation
    ///     to update.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{GroupName}/{{authRoleId:Guid}}/translations/{{authRoleTranslationId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleTranslationDto>]
    Task<Result<AuthRoleTranslationDto, Problem>> UpdateAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        [Body(BodySerializationMethod.Serialized)] AuthRoleTranslationUpdateDto authRoleTranslationUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Creates a new translation for role with the specified identifier <paramref name="authRoleId" /> and
    ///     <see name="AuthRoleTranslationCreateDto.CultureCode" />.
    /// </summary>
    /// <param name="authRoleId">The unique identifier of the authentication role to create a translation for.</param>
    /// <param name="authRoleTranslationCreateDto">
    ///     The data transfer object containing the information of the role translation
    ///     to create.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{GroupName}/{{authRoleId:Guid}}/translations")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleTranslationDto>(201)]
    Task<Result<AuthRoleTranslationDto, Problem>> CreateAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] AuthRoleTranslationCreateDto authRoleTranslationCreateDto,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Deletes the translation for role with the specified identifier <paramref name="authRoleId" /> and
    ///     <paramref name="authRoleTranslationId" />.
    /// </summary>
    /// <param name="authRoleId">The unique identifier of the role whose translation is to be deleted.</param>
    /// <param name="authRoleTranslationId">The unique identifier of the roles translation.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="Result{TSuccess, TFailure}" /> containing the deleted <see cref="AuthRoleTranslationDto" /> on
    ///     success,  or a <see cref="Problem" /> describing the error on failure.
    /// </returns>
    [Delete($"{GroupName}/{{authRoleId:Guid}}/translations/{{authRoleTranslationId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleTranslationDto>]
    Task<Result<AuthRoleTranslationDto, Problem>> DeleteAuthRoleTranslationAsync(
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleDto>]
    Task<Result<AuthRoleDto, Problem>> GetAuthRoleByIdAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the translations for the authentication role with the specified identifier <paramref name="authRoleId" />
    ///     .
    /// </summary>
    /// <param name="authRoleId">The unique identifier of the role to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/{{authRoleId:Guid}}/translations")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<AuthRoleTranslationDto>>]
    Task<Result<IReadOnlyList<AuthRoleTranslationDto>, Problem>> GetAuthRoleTranslationsAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of authentication role with translations.</summary>
    /// <param name="privateRequest">The privateRequest to filter and page the authentication roles.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/with-translation")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<AuthRoleWithTranslationsDto>>]
    Task<Result<PagedResult<AuthRoleWithTranslationsDto>, Problem>> GetAuthRolesWithTranslationsAsync(
        AuthRolePrivateRequest privateRequest,
        CancellationToken cancellationToken = default);

    /// <summary>Checks if a role with the given name exists, optionally excluding a specific role by id.</summary>
    /// <param name="roleName">The name of the role to check.</param>
    /// <param name="excludedRoleId">The id of the role to exclude from the check (optional).</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>True if a role with the given name exists, otherwise false.</returns>
    [Get($"{GroupName}/exists-role-with-name")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ExistsAuthRoleWithNameAsync(
        string roleName,
        AuthRoleId? excludedRoleId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Adds the claim to the authentication role with the specified identifier <paramref name="authRoleId" />. The
    ///     claim is added even when a claim of the same type exists already, because a role can hold multiple values per type.
    /// </summary>
    /// <param name="authRoleId">The unique identifier of the role the claim belongs to.</param>
    /// <param name="claim">The claim to add.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{GroupName}/{{authRoleId:Guid}}/claims")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleDto>(201)]
    Task<Result<AuthRoleDto, Problem>> AddAuthRoleClaimAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Removes the claim matching the type and value of <paramref name="claim" /> from the authentication role with
    ///     the specified identifier <paramref name="authRoleId" />.
    /// </summary>
    /// <param name="authRoleId">The unique identifier of the role the claim belongs to.</param>
    /// <param name="claim">The claim to remove; type and value identify the claim.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{GroupName}/{{authRoleId:Guid}}/claims")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRoleDto>]
    Task<Result<AuthRoleDto, Problem>> RemoveAuthRoleClaimAsync(
        AuthRoleId authRoleId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the claims of the authentication role with the specified identifier <paramref name="authRoleId" />.</summary>
    /// <param name="authRoleId">The unique identifier of the role whose claims are to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/{{authRoleId:Guid}}/claims")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<ClaimDto>>]
    Task<Result<IReadOnlyList<ClaimDto>, Problem>> GetAuthRoleClaimsAsync(
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);
}
