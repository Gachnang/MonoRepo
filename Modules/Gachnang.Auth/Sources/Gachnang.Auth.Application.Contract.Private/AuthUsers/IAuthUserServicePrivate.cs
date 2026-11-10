using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines the private contract for managing authentication users.</summary>
public interface IAuthUserServicePrivate : IAuthUserServicePublic
{
    /// <summary>Updates an existing user.</summary>
    Task<Result<AuthUserDto, Problem>> UpdateAuthUserAsync(
        UserId userId,
        AuthUserUpdateDto authUserUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new user.</summary>
    Task<Result<AuthUserDto, Problem>> CreateAuthUserAsync(
        AuthUserCreateDto authUserCreateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the user by id.</summary>
    Task<Result<AuthUserDto, Problem>> DeleteAuthUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the user by id.</summary>
    Task<Result<AuthUserDto, Problem>> GetAuthUserByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of users matching the request.</summary>
    Task<Result<PagedResult<AuthUserDto>, Problem>> GetAuthUsersAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user with the given name exists, optionally excluding one id.</summary>
    Task<Result<bool, Problem>> ExistsAuthUserWithNameAsync(
        string userName,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a user with the given email exists, optionally excluding one id.</summary>
    Task<Result<bool, Problem>> ExistsAuthUserWithEmailAsync(
        string email,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Sends the token with which the user can reset its password to its email.</summary>
    Task<Result<bool, Problem>> SendPasswordResetTokenAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the user to a global role and returns the user with its resolved roles.</summary>
    Task<Result<AuthUserWithRolesDto, Problem>> AddAuthUserToRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the user from a global role and returns the user with its resolved roles.</summary>
    Task<Result<AuthUserWithRolesDto, Problem>> RemoveAuthUserFromRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the user by id including its global role ids.</summary>
    Task<Result<AuthUserWithRolesDto, Problem>> GetAuthUserWithRolesByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of users with their global (public) role ids.</summary>
    Task<Result<PagedResult<AuthUserWithRolesDto>, Problem>> GetAuthUserWithRolesAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all users.</summary>
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenUsersAsync(CancellationToken cancellationToken = default);

    /// <summary>Resets the password of the user found by its email with the token that was generated before.</summary>
    Task<Result<bool, Problem>> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>Confirms the email of the user with the token that was generated before.</summary>
    Task<Result<AuthUserDto, Problem>> ConfirmEmailAsync(
        UserId userId,
        string token,
        CancellationToken cancellationToken = default);

    /// <summary>Sends a new email confirmation token for the user to its email.</summary>
    Task<Result<bool, Problem>> SendEmailConfirmationTokenAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the lockout for the user.</summary>
    Task<Result<AuthUserDto, Problem>> SetLockoutEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>Clears the lockout of the user: resets the count of failed accesses and clears the lockout end.</summary>
    Task<Result<AuthUserDto, Problem>> ResetLockoutAsync(UserId userId, CancellationToken cancellationToken = default);

    /// <summary>Gets the two factor providers that are valid for the user.</summary>
    Task<Result<IReadOnlyList<string>, Problem>> GetValidTwoFactorProvidersAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the two factor authentication for the user.</summary>
    Task<Result<AuthUserDto, Problem>> SetTwoFactorEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the user to a tenant.</summary>
    Task<Result<AuthUserDto, Problem>> AddAuthUserToTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the user from a tenant.</summary>
    Task<Result<AuthUserDto, Problem>> RemoveAuthUserFromTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets all tenants the user belongs to.</summary>
    Task<Result<IReadOnlyList<AuthTenantDto>, Problem>> GetAuthUserTenantsAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a role to the user within a tenant.</summary>
    Task<Result<AuthUserDto, Problem>> AddAuthRoleToAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a role from the user within a tenant.</summary>
    Task<Result<AuthUserDto, Problem>> RemoveAuthRoleFromAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the claim to the user or replaces it when a claim of that type exists already.</summary>
    Task<Result<AuthUserDto, Problem>> SetUserClaimAsync(
        UserId userId,
        ClaimDto claim,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the claim from the user.</summary>
    Task<Result<AuthUserDto, Problem>> RemoveUserClaimAsync(
        UserId userId,
        ClaimDto claim,
        CancellationToken cancellationToken = default);
}