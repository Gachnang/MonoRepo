using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines the private contract for managing authentication users.</summary>
[WithTags(nameof(AuthUsers))]
public interface IAuthUserServicePrivate : IAuthUserServicePublic
{
    /// <summary>Updates an existing user.</summary>
    [Put($"{GroupName}/{{userId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> UpdateAuthUserAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] AuthUserUpdateDto authUserUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new user.</summary>
    [Post($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>(201)]
    Task<Result<AuthUserDto, Problem>> CreateAuthUserAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserCreateDto authUserCreateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the user by id.</summary>
    [Delete($"{GroupName}/{{userId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> DeleteAuthUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the user by id.</summary>
    [Get($"{GroupName}/{{userId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> GetAuthUserByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of users matching the request.</summary>
    [Get($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<AuthUserDto>>]
    Task<Result<PagedResult<AuthUserDto>, Problem>> GetAuthUsersAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user with the given name exists, optionally excluding one id.</summary>
    [Get($"{GroupName}/exists-user-with-name")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ExistsAuthUserWithNameAsync(
        string userName,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user with the given email exists, optionally excluding one id.</summary>
    [Get($"{GroupName}/exists-user-with-email")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ExistsAuthUserWithEmailAsync(
        string email,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Sends the token with which the user can reset its password to its email.</summary>
    [Post($"{GroupName}/{{userId:Guid}}/password-reset-token")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> SendPasswordResetTokenAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the user to a global role and returns the user with its resolved roles.</summary>
    [Post($"{GroupName}/{{userId:Guid}}/roles/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserWithRolesDto>(201)]
    Task<Result<AuthUserWithRolesDto, Problem>> AddAuthUserToRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the user from a global role and returns the user with its resolved roles.</summary>
    [Delete($"{GroupName}/{{userId:Guid}}/roles/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserWithRolesDto>]
    Task<Result<AuthUserWithRolesDto, Problem>> RemoveAuthUserFromRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the user by id including its global role ids.</summary>
    [Get($"{GroupName}/{{userId:Guid}}/with-roles")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserWithRolesDto>]
    Task<Result<AuthUserWithRolesDto, Problem>> GetAuthUserWithRolesByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of users with their global (public) role ids.</summary>
    [Get($"{GroupName}/with-roles")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<AuthUserWithRolesDto>>]
    Task<Result<PagedResult<AuthUserWithRolesDto>, Problem>> GetAuthUserWithRolesAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all users.</summary>
    [Get($"{GroupName}/max-concurrency-token-users")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<long>]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenUsersAsync(CancellationToken cancellationToken = default);

    /// <summary>Resets the password of the user found by its email with the token that was generated before.</summary>
    [Post($"{GroupName}/password-reset")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ResetPasswordAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserPasswordResetDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Confirms the email of the user with the token that was generated before.</summary>
    [Post($"{GroupName}/{{userId:Guid}}/email-confirmation")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> ConfirmEmailAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] string token,
        CancellationToken cancellationToken = default);

    /// <summary>Sends a new email confirmation token for the user to its email.</summary>
    [Post($"{GroupName}/{{userId:Guid}}/email-confirmation-token")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> SendEmailConfirmationTokenAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the lockout for the user.</summary>
    [Put($"{GroupName}/{{userId:Guid}}/lockout")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> SetLockoutEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>Clears the lockout of the user: resets the count of failed accesses and clears the lockout end.</summary>
    [Delete($"{GroupName}/{{userId:Guid}}/lockout")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> ResetLockoutAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the two factor providers that are valid for the user.</summary>
    [Get($"{GroupName}/{{userId:Guid}}/two-factor/providers")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<string>>]
    Task<Result<IReadOnlyList<string>, Problem>> GetValidTwoFactorProvidersAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the two factor authentication for the user.</summary>
    [Put($"{GroupName}/{{userId:Guid}}/two-factor")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> SetTwoFactorEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the user to a tenant.</summary>
    [Post($"{GroupName}/{{userId:Guid}}/tenants/{{tenantId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>(201)]
    Task<Result<AuthUserDto, Problem>> AddAuthUserToTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the user from a tenant.</summary>
    [Delete($"{GroupName}/{{userId:Guid}}/tenants/{{tenantId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> RemoveAuthUserFromTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all tenants the user belongs to.</summary>
    [Get($"{GroupName}/{{userId:Guid}}/tenants")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<AuthTenantDto>>]
    Task<Result<IReadOnlyList<AuthTenantDto>, Problem>> GetAuthUserTenantsAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a role to the user within a tenant.</summary>
    [Post($"{GroupName}/{{userId:Guid}}/tenants/{{tenantId:Guid}}/roles/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>(201)]
    Task<Result<AuthUserDto, Problem>> AddAuthRoleToAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a role from the user within a tenant.</summary>
    [Delete($"{GroupName}/{{userId:Guid}}/tenants/{{tenantId:Guid}}/roles/{{authRoleId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> RemoveAuthRoleFromAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the claim to the user or replaces it when a claim of that type exists already.</summary>
    [Put($"{GroupName}/{{userId:Guid}}/claims")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> SetUserClaimAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the claim from the user.</summary>
    [Delete($"{GroupName}/{{userId:Guid}}/claims")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthUserDto>]
    Task<Result<AuthUserDto, Problem>> RemoveUserClaimAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);
}
