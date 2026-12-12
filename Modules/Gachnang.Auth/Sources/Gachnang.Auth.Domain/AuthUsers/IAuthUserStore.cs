using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a store for managing user accounts in the authentication system.</summary>
public interface IAuthUserStore : IProtectedUserStore<AuthUser>,
    IUserRoleStore<AuthUser>,
    IUserLoginStore<AuthUser>,
    IUserClaimStore<AuthUser>,
    IUserPasswordStore<AuthUser>,
    IUserSecurityStampStore<AuthUser>,
    IUserEmailStore<AuthUser>,
    IUserLockoutStore<AuthUser>,
    IUserPhoneNumberStore<AuthUser>,
    IUserTwoFactorStore<AuthUser>,
    IUserAuthenticationTokenStore<AuthUser>,
    IUserAuthenticatorKeyStore<AuthUser>,
    IUserTwoFactorRecoveryCodeStore<AuthUser>
{
    /// <summary>Gets a list of user-tenant associations for the specified user.</summary>
    /// <param name="user">The user whose tenants are to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A list of <see cref="AuthUserTenant" /> associated with the specified user.</returns>
    Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsAsync(
        AuthUser user,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of user-tenant associations for the specified tenant.</summary>
    /// <param name="authTenant">The tenant whose user associations are to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A list of <see cref="AuthUserTenant" /> associated with the specified tenant.</returns>
    Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsAsync(
        AuthTenant authTenant,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the user-tenant association for the specified user and tenant.</summary>
    /// <param name="user">The user.</param>
    /// <param name="authTenant">The tenant.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The <see cref="AuthUserTenant" /> association if found; otherwise, <c>null</c>.</returns>
    Task<AuthUserTenant?> GetUserTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default);

    /// <summary>Associates a user with a tenant.</summary>
    /// <param name="user">The user to be added to the tenant.</param>
    /// <param name="authTenant">The tenant to which the user will be added.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The created <see cref="AuthUserTenant" /> association.</returns>
    Task<AuthUserTenant> AddUserToTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a user from a tenant.</summary>
    /// <param name="user">The user to be removed from the tenant.</param>
    /// <param name="authTenant">The tenant from which the user will be removed.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The removed <see cref="AuthUserTenant" /> association.</returns>
    Task<AuthUserTenant?> RemoveUserFromTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the roles associated with the specified user-tenant association.</summary>
    /// <param name="userTenant">The user-tenant association whose roles should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRole>> GetRolesForUserTenantAsync(
        AuthUserTenant userTenant,
        CancellationToken cancellationToken = default);

    /// <summary>Adds the role to the specified user-tenant association.</summary>
    /// <param name="userTenant">The user-tenant association who gets added the role.</param>
    /// <param name="role">The role to add.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task AddRoleToUserTenantAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the role from the specified user-tenant association.</summary>
    /// <param name="userTenant">The user-tenant association who gets removed the role.</param>
    /// <param name="role">The role to remove.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task RemoveRoleFromUserTenantAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default);

    /// <summary>Returns a flag indicating whether the specified user-tenant association is a member of the given role.</summary>
    /// <param name="userTenant">The user-tenant association whose role membership should be checked.</param>
    /// <param name="role">The role to be checked.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<bool> IsUserTenantInRoleAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default);

    /// <summary>Returns a list of user-tenant associations who are members of the given role.</summary>
    /// <param name="role">The role whose membership should be returned.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsInRoleAsync(
        AuthRole role,
        CancellationToken cancellationToken = default);
}
