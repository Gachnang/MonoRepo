using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Refit;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines the refit contract of the user service endpoints.</summary>
[WithTags(nameof(AuthUsers))]
// TODO: Remove this interface, use IAuthUserServicePrivate
[Obsolete("IAuthUserServicePrivate is the right interface, this one should not be used")]
public interface IAuthUserServiceApi
{
    /// <summary>Gets the authenticated user of the current request.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPublic.Users.Current}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the roles resolved for the authenticated user of the current request.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPublic.Users.CurrentRoles}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthRoleDto>>]
    Task<IReadOnlyList<AuthRoleDto>> GetCurrentUserRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Changes the password of the authenticated user.</summary>
    /// <param name="dto">The current and the new password of the authenticated user.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if the password was changed; otherwise <see langword="false"/>.</returns>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPublic.Users.CurrentPassword}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ChangeOwnPasswordAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserPasswordChangeDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the two factor authentication for the authenticated user.</summary>
    /// <param name="dto">The value to enable or disable two factor authentication for the authenticated user.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPublic.Users.CurrentTwoFactor}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> SetOwnTwoFactorEnabledAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserTwoFactorToggleDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Verifies a two factor token against the authenticated user.</summary>
    /// <param name="dto">The provider and the two factor token to verify.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if the token is valid; otherwise <see langword="false"/>.</returns>
    [Post(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPublic.Users.CurrentTwoFactorVerification}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> VerifyOwnTwoFactorTokenAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserTwoFactorVerificationDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new user.</summary>
    /// <param name="dto">The data of the user to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>(201)]
    Task<AuthUserDto> CreateAuthUserAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserCreateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of users matching the request.</summary>
    /// <param name="request">The request to filter and page the users.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthUserDto>>]
    Task<PagedResult<AuthUserDto>> GetAuthUsersAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the user by id.</summary>
    /// <param name="userId">The unique identifier of the user to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> DeleteAuthUserAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the user by id.</summary>
    /// <param name="userId">The unique identifier of the user to retrieve.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> GetAuthUserByIdAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing user.</summary>
    /// <param name="userId">The unique identifier of the user to update.</param>
    /// <param name="dto">The data of the user to apply.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> UpdateAuthUserAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] AuthUserUpdateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user with the given name exists, optionally excluding one id.</summary>
    /// <param name="userName">The name of the user to check.</param>
    /// <param name="excludedUserId">The id of a user to exclude from the check, if any.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if a user with the given name exists; otherwise <see langword="false"/>.</returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.ExistsWithName}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ExistsAuthUserWithNameAsync(
        string userName,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user with the given email exists, optionally excluding one id.</summary>
    /// <param name="email">The email of the user to check.</param>
    /// <param name="excludedUserId">The id of a user to exclude from the check, if any.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if a user with the given email exists; otherwise <see langword="false"/>.</returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.ExistsWithEmail}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ExistsAuthUserWithEmailAsync(
        string email,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default);

    // anonymous end-user flow: the token sent to the registered email is the proof, so it has to answer on public too
    /// <summary>Sends the token with which the user can reset its password to its email.</summary>
    /// <param name="userId">The unique identifier of the user to send the reset token for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> when the token was handed out to the mail sender; otherwise <see langword="false"/>.</returns>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.PasswordResetToken}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> SendPasswordResetTokenAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Adds the user to a global role and returns the user with its resolved roles.</summary>
    /// <param name="userId">The unique identifier of the user to add to the role.</param>
    /// <param name="authRoleId">The unique identifier of the role to add the user to.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.RolesById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserWithRolesDto>(201)]
    Task<AuthUserWithRolesDto> AddAuthUserToRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the user from a global role and returns the user with its resolved roles.</summary>
    /// <param name="userId">The unique identifier of the user to remove from the role.</param>
    /// <param name="authRoleId">The unique identifier of the role to remove the user from.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.RolesById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserWithRolesDto>]
    Task<AuthUserWithRolesDto> RemoveAuthUserFromRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the user by id including its global role ids.</summary>
    /// <param name="userId">The unique identifier of the user to retrieve.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.WithRolesById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserWithRolesDto>]
    Task<AuthUserWithRolesDto> GetAuthUserWithRolesByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of users with their global (public) role ids.</summary>
    /// <param name="request">The request to filter and page the users.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.WithRoles}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthUserWithRolesDto>>]
    Task<PagedResult<AuthUserWithRolesDto>> GetAuthUserWithRolesAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all users.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The highest concurrency token of all users, or <see langword="null" /> when no user exists.</returns>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.MaxConcurrencyTokenUsers}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<long>]
    Task<long?> GetMaxConcurrencyTokenUsersAsync(CancellationToken cancellationToken = default);

    // anonymous end-user flow: the token is the proof, no authenticated caller required
    /// <summary>Resets the password of the user found by its email with the token that was generated before.</summary>
    /// <param name="dto">The email, the reset token and the new password.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if the password was reset; otherwise <see langword="false"/>.</returns>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.PasswordReset}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ResetPasswordAsync(
        [Body(BodySerializationMethod.Serialized)] AuthUserPasswordResetDto dto,
        CancellationToken cancellationToken = default);

    // anonymous end-user flow: the token is the proof, no authenticated caller required
    /// <summary>Confirms the email of the user with the token that was generated before.</summary>
    /// <param name="userId">The unique identifier of the user whose email is confirmed.</param>
    /// <param name="token">The confirmation token that was sent to the email address.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.EmailConfirmation}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> ConfirmEmailAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] string token,
        CancellationToken cancellationToken = default);

    // anonymous end-user flow: the token sent to the registered email is the proof, so it has to answer on public too
    /// <summary>Sends a new email confirmation token for the user to its email.</summary>
    /// <param name="userId">The unique identifier of the user to send the confirmation token for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> when the token was handed out to the mail sender; otherwise <see langword="false"/>.</returns>
    [Post(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.EmailConfirmationToken}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> SendEmailConfirmationTokenAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the lockout for the user.</summary>
    /// <param name="userId">The unique identifier of the user to change the lockout for.</param>
    /// <param name="enabled"><see langword="true" /> to enable the lockout; otherwise <see langword="false"/>.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.Lockout}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> SetLockoutEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>Clears the lockout of the user: resets the count of failed accesses and clears the lockout end.</summary>
    /// <param name="userId">The unique identifier of the user to unlock.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.Lockout}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> ResetLockoutAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the two factor providers that are valid for the user.</summary>
    /// <param name="userId">The unique identifier of the user to get the providers for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TwoFactorProviders}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<string>>]
    Task<IReadOnlyList<string>> GetValidTwoFactorProvidersAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the two factor authentication for the user.</summary>
    /// <param name="userId">The unique identifier of the user to change the two factor authentication for.</param>
    /// <param name="enabled"><see langword="true" /> to enable two factor authentication; otherwise <see langword="false"/>.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TwoFactor}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> SetTwoFactorEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the user to a tenant.</summary>
    /// <param name="userId">The unique identifier of the user to add to the tenant.</param>
    /// <param name="tenantId">The unique identifier of the tenant the user joins.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TenantMembership}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>(201)]
    Task<AuthUserDto> AddAuthUserToTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the user from a tenant.</summary>
    /// <param name="userId">The unique identifier of the user to remove from the tenant.</param>
    /// <param name="tenantId">The unique identifier of the tenant the user leaves.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TenantMembership}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> RemoveAuthUserFromTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all tenants the user belongs to.</summary>
    /// <param name="userId">The unique identifier of the user to get the tenants for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TenantsById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<IReadOnlyList<AuthTenantDto>>]
    Task<IReadOnlyList<AuthTenantDto>> GetAuthUserTenantsAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a role to the user within a tenant.</summary>
    /// <param name="userId">The unique identifier of the user to grant the role to.</param>
    /// <param name="tenantId">The unique identifier of the tenant the role is granted in.</param>
    /// <param name="authRoleId">The unique identifier of the role to grant.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TenantRole}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>(201)]
    Task<AuthUserDto> AddAuthRoleToAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a role from the user within a tenant.</summary>
    /// <param name="userId">The unique identifier of the user to revoke the role from.</param>
    /// <param name="tenantId">The unique identifier of the tenant the role is revoked in.</param>
    /// <param name="authRoleId">The unique identifier of the role to revoke.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.TenantRole}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> RemoveAuthRoleFromAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the claim to the user or replaces it when a claim of that type exists already.</summary>
    /// <param name="userId">The unique identifier of the user to set the claim for.</param>
    /// <param name="claim">The type and value of the claim to set.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.Claims}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> SetUserClaimAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the claim from the user.</summary>
    /// <param name="userId">The unique identifier of the user to remove the claim from.</param>
    /// <param name="claim">The type and value of the claim to remove.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Users.Group}/{AuthRoutesPrivate.Users.Claims}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthUserDto>]
    Task<AuthUserDto> RemoveUserClaimAsync(
        UserId userId,
        [Body(BodySerializationMethod.Serialized)] ClaimDto claim,
        CancellationToken cancellationToken = default);
}
