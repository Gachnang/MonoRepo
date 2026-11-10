using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthUsers;

/// <summary>
///     Wraps the stores around our own repositories.
///     <para>
///         Every read merges what the current unit of work has not committed yet, so a user, role or claim added in
///         the same transaction is found before it is saved; nothing crosses the commit boundary.
///     </para>
/// </summary>
internal sealed class AuthUserStore : IAuthUserStore
{
    private const string InternalLoginProvider = "[AspNetUserStore]";
    private const string AuthenticatorKeyTokenName = "AuthenticatorKey";
    private const string RecoveryCodeTokenName = "RecoveryCodes";
    private readonly IAuthRoleStore _roleStore;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthUserStore(IAuthUnitOfWork unitOfWork, IAuthRoleStore roleStore)
    {
        _unitOfWork = unitOfWork;
        _roleStore = roleStore;
    }

    /// <inheritdoc />
    public async Task AddToRoleAsync(AuthUser user, string roleName, CancellationToken cancellationToken)
    {
        AuthRole? role = await _roleStore.FindByNameAsync(roleName, cancellationToken);
        if (role == null)
        {
            throw new InvalidOperationException($"Role \"{roleName}\" could not be found");
        }

        // before we add the role, we need to check if the role already exists on user and is just deleted
        // SoftDelete is possible for the AuthUserRole entity and we will keep history
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            AuthUserRole? userRole =
                await _unitOfWork.AuthUserRoles.GetByUserIdAndRoleIdWithLocalChangesAsync(
                    user.Id,
                    role.Id,
                    cancellationToken);

            if (userRole != null)
            {
                userRole.Undelete();
                await _unitOfWork.AuthUserRoles.UpdateAsync(userRole, cancellationToken);
            }
            else
            {
                await _unitOfWork.AuthUserRoles.AddAsync(
                    new() { UserId = user.Id, RoleId = role.Id },
                    cancellationToken);
            }
        }
    }

    /// <inheritdoc />
    public async Task RemoveFromRoleAsync(AuthUser user, string roleName, CancellationToken cancellationToken)
    {
        AuthRole? role = await _roleStore.FindByNameAsync(roleName, cancellationToken);
        if (role == null)
        {
            return;
        }

        AuthUserRole? userRole =
            await _unitOfWork.AuthUserRoles.GetByUserIdAndRoleIdWithLocalChangesAsync(
                user.Id,
                role.Id,
                cancellationToken);
        if (userRole == null)
        {
            return;
        }

        await _unitOfWork.AuthUserRoles.RemoveAsync(userRole, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IList<string>> GetRolesAsync(AuthUser user, CancellationToken cancellationToken)
    {
        IReadOnlyList<AuthRole> roles =
            await _unitOfWork.AuthUserRoles.GetRolesByUserIdWithLocalChangesAsync(user.Id, cancellationToken);
        return roles.Select(r => r.Name).ToList();
    }

    /// <inheritdoc />
    public async Task<bool> IsInRoleAsync(AuthUser user, string roleName, CancellationToken cancellationToken)
    {
        AuthRole? role = await _roleStore.FindByNameAsync(roleName, cancellationToken);
        if (role == null)
        {
            return false;
        }

        AuthUserRole? userRole =
            await _unitOfWork.AuthUserRoles.GetByUserIdAndRoleIdWithLocalChangesAsync(
                user.Id,
                role.Id,
                cancellationToken);
        return userRole != null && !userRole.IsDeleted;
    }

    /// <inheritdoc />
    public async Task<IList<AuthUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        AuthRole? role = await _roleStore.FindByNameAsync(roleName, cancellationToken);
        if (role == null)
        {
            return new List<AuthUser>();
        }

        IReadOnlyList<AuthUserRole> userRoles =
            await _unitOfWork.AuthUserRoles.GetByRoleIdWithLocalChangesAsync(role.Id, cancellationToken);
        IReadOnlyList<AuthUser> users = await _unitOfWork.AuthUsers.GetByIdsAsync(
            userRoles.Select(ur => ur.UserId),
            cancellationToken: cancellationToken);
        return users.ToList();
    }

    /// <inheritdoc />
    public async Task<IList<Claim>> GetClaimsAsync(AuthUser user, CancellationToken cancellationToken)
    {
        IReadOnlyList<AuthUserClaim> userClaims =
            await _unitOfWork.AuthUserClaims.GetByUserIdAsync(user.Id, cancellationToken: cancellationToken);
        return userClaims.Select(c => c.ToClaim()).ToList();
    }

    /// <inheritdoc />
    public async Task AddClaimsAsync(AuthUser user, IEnumerable<Claim> claims, CancellationToken cancellationToken)
    {
        // before we add the claim, we need to check if the claim already exists on user and is just deleted
        // SoftDelete is possible for the AuthUserClaim entity and we will keep history
        List<Claim> claimsToAdd = claims.ToList();
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            List<AuthUserClaim> claimsFromDb =
                (await _unitOfWork.AuthUserClaims.GetByUserIdWithLocalChangesAsync(user.Id, cancellationToken))
                .Where(x => claimsToAdd.Exists(c => c.Type.Equals(x.ClaimType, StringComparison.Ordinal)))
                .ToList();

            // the same claimType can exist multiple times with different claim values
            foreach (AuthUserClaim claimFromDb in claimsFromDb)
            {
                Claim claimToAdd = claimsToAdd.First(c =>
                    c.Type.Equals(claimFromDb.ClaimType, StringComparison.OrdinalIgnoreCase) &&
                    c.Value.Equals(claimFromDb.ClaimValue, StringComparison.Ordinal));

                claimFromDb.Undelete();
                claimFromDb.InitializeFromClaim(claimToAdd);

                await _unitOfWork.AuthUserClaims.UpdateAsync(claimFromDb, cancellationToken);
                claimsToAdd.Remove(claimToAdd);
            }

            // not found claims will be added as new
            foreach (Claim claimToAdd in claimsToAdd)
            {
                AuthUserClaim authUserClaimToAdd = new()
                {
                    UserId = user.Id, ClaimType = claimToAdd.Type, ClaimValue = claimToAdd.Value,
                };
                authUserClaimToAdd.InitializeFromClaim(claimToAdd);

                await _unitOfWork.AuthUserClaims.AddAsync(authUserClaimToAdd, cancellationToken);
            }
        }
    }

    /// <inheritdoc />
    public async Task ReplaceClaimAsync(AuthUser user, Claim claim, Claim newClaim, CancellationToken cancellationToken)
    {
        List<AuthUserClaim> matchedClaims =
            (await _unitOfWork.AuthUserClaims.GetByUserIdAndClaimTypeWithLocalChangesAsync(
                user.Id,
                claim.Type,
                cancellationToken))
            .Where(uc => string.Equals(uc.ClaimValue, claim.Value, StringComparison.Ordinal))
            .ToList();

        foreach (AuthUserClaim matchedClaim in matchedClaims)
        {
            matchedClaim.ClaimValue = newClaim.Value;
            matchedClaim.ClaimType = newClaim.Type;
            matchedClaim.InitializeFromClaim(newClaim);

            await _unitOfWork.AuthUserClaims.UpdateAsync(matchedClaim, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task RemoveClaimsAsync(AuthUser user, IEnumerable<Claim> claims, CancellationToken cancellationToken)
    {
        foreach (Claim claim in claims)
        {
            List<AuthUserClaim> matchedClaims =
                (await _unitOfWork.AuthUserClaims.GetByUserIdAndClaimTypeWithLocalChangesAsync(
                    user.Id,
                    claim.Type,
                    cancellationToken))
                .Where(uc => string.Equals(uc.ClaimValue, claim.Value, StringComparison.Ordinal))
                .ToList();

            if (matchedClaims.Count > 0)
            {
                await _unitOfWork.AuthUserClaims.RemoveRangeAsync(matchedClaims, cancellationToken);
            }
        }
    }

    /// <inheritdoc />
    public async Task<IList<AuthUser>> GetUsersForClaimAsync(Claim claim, CancellationToken cancellationToken)
    {
        // Fallback to scanning all claims as repository does not expose a direct query by claim
        IReadOnlyList<AuthUserClaim> allClaims =
            await _unitOfWork.AuthUserClaims.GetAllAsync(cancellationToken: cancellationToken);
        List<Guid> userIds = allClaims
            .Where(c => string.Equals(c.ClaimType, claim.Type, StringComparison.Ordinal) &&
                        string.Equals(c.ClaimValue, claim.Value, StringComparison.Ordinal))
            .Select(c => c.UserId)
            .Distinct()
            .ToList();

        IReadOnlyList<AuthUser> users = await _unitOfWork.AuthUsers.GetByIdsAsync(
            userIds,
            cancellationToken: cancellationToken);
        return users.ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsAsync(
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserTenants.GetByUserIdWithLocalChangesAsync(user.Id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsAsync(
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserTenants.GetByTenantIdWithLocalChangesAsync(authTenant.Id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserTenant?> GetUserTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserTenants.GetByUserIdAndTenantIdWithLocalChangesAsync(
            user.Id,
            authTenant.Id,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserTenant> AddUserToTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            AuthUserTenant? existing =
                await _unitOfWork.AuthUserTenants.GetByUserIdAndTenantIdWithLocalChangesAsync(
                    user.Id,
                    authTenant.Id,
                    cancellationToken);

            if (existing != null && !existing.IsDeleted)
            {
                return existing;
            }

            if (existing != null && existing.IsDeleted)
            {
                existing.Undelete();

                await _unitOfWork.AuthUserTenants.UpdateAsync(existing, cancellationToken);
                return existing;
            }

            AuthUserTenant newUserTenant = new() { AuthUserId = user.Id, TenantId = authTenant.Id };
            await _unitOfWork.AuthUserTenants.AddAsync(newUserTenant, cancellationToken);

            return newUserTenant;
        }
    }

    /// <inheritdoc />
    public async Task<AuthUserTenant?> RemoveUserFromTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        AuthUserTenant? userTenant =
            await _unitOfWork.AuthUserTenants.GetByUserIdAndTenantIdWithLocalChangesAsync(
                user.Id,
                authTenant.Id,
                cancellationToken);

        if (userTenant == null)
        {
            return null;
        }

        userTenant = await _unitOfWork.AuthUserTenants.RemoveAsync(userTenant, cancellationToken);

        return userTenant!;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetRolesForUserTenantAsync(
        AuthUserTenant userTenant,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuthUserTenantRole> userTenantRoles =
            await _unitOfWork.AuthUserTenantRoles.GetByUserTenantIdWithLocalChangesAsync(
                userTenant.Id,
                cancellationToken);
        return await _unitOfWork.AuthRoles.GetByIdsAsync(
            userTenantRoles.Select(userTenantRole => userTenantRole.AuthRoleId),
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddRoleToUserTenantAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            AuthUserTenantRole? existing =
                await _unitOfWork.AuthUserTenantRoles.GetByUserTenantIdAndRoleIdWithLocalChangesAsync(
                    userTenant.Id,
                    role.Id,
                    cancellationToken);

            if (existing != null && !existing.IsDeleted)
            {
                return;
            }

            if (existing != null && existing.IsDeleted)
            {
                existing.Undelete();
                await _unitOfWork.AuthUserTenantRoles.UpdateAsync(existing, cancellationToken);

                return;
            }

            AuthUserTenantRole newRole = new() { AuthUserTenantId = userTenant.Id, AuthRoleId = role.Id };
            await _unitOfWork.AuthUserTenantRoles.AddAsync(newRole, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task RemoveRoleFromUserTenantAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        AuthUserTenantRole? userTenantRole =
            await _unitOfWork.AuthUserTenantRoles.GetByUserTenantIdAndRoleIdWithLocalChangesAsync(
                userTenant.Id,
                role.Id,
                cancellationToken);

        if (userTenantRole == null || userTenantRole.IsDeleted)
        {
            return;
        }

        await _unitOfWork.AuthUserTenantRoles.RemoveAsync(userTenantRole, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsUserTenantInRoleAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        AuthUserTenantRole? userTenantRole =
            await _unitOfWork.AuthUserTenantRoles.GetByUserTenantIdAndRoleIdWithLocalChangesAsync(
                userTenant.Id,
                role.Id,
                cancellationToken);

        return userTenantRole != null && !userTenantRole.IsDeleted;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsInRoleAsync(
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuthUserTenantRole> userTenantRoles =
            await _unitOfWork.AuthUserTenantRoles.GetByRoleIdWithLocalChangesAsync(role.Id, cancellationToken);
        return await _unitOfWork.AuthUserTenants.GetByIdsAsync(
            userTenantRoles.Select(userTenantRole => userTenantRole.AuthUserTenantId),
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // nothing to dispose
    }

    /// <inheritdoc />
    public Task<string> GetUserIdAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.Id.ToString(null, CultureInfo.InvariantCulture));
    }

    /// <inheritdoc />
    public Task<string?> GetUserNameAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.UserName);
    }

    /// <inheritdoc />
    public Task SetUserNameAsync(AuthUser user, string? userName, CancellationToken cancellationToken)
    {
        user.UserName = userName;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetNormalizedUserNameAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.NormalizedUserName);
    }

    /// <inheritdoc />
    public Task SetNormalizedUserNameAsync(AuthUser user, string? normalizedName, CancellationToken cancellationToken)
    {
        user.NormalizedUserName = normalizedName;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<IdentityResult> CreateAsync(AuthUser user, CancellationToken cancellationToken)
    {
        await _unitOfWork.AuthUsers.AddAsync(user, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public async Task<IdentityResult> UpdateAsync(AuthUser user, CancellationToken cancellationToken)
    {
        await _unitOfWork.AuthUsers.UpdateAsync(user, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public async Task<IdentityResult> DeleteAsync(AuthUser user, CancellationToken cancellationToken)
    {
        await _unitOfWork.AuthUsers.RemoveAsync(user, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public async Task<AuthUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(userId, CultureInfo.InvariantCulture, out Guid id))
        {
            return null;
        }

        return await _unitOfWork.AuthUsers.GetByIdAsync(id, cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<AuthUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
    {
        return _unitOfWork.AuthUsers.GetByUserNameWithLocalChangesAsync(normalizedUserName, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddLoginAsync(AuthUser user, UserLoginInfo login, CancellationToken cancellationToken)
    {
        AuthUserLogin entity = new()
        {
            UserId = user.Id,
            ProviderKey = login.ProviderKey,
            LoginProvider = login.LoginProvider,
            ProviderDisplayName = login.ProviderDisplayName,
        };
        await _unitOfWork.AuthUserLogins.AddAsync(entity, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RemoveLoginAsync(
        AuthUser user,
        string loginProvider,
        string providerKey,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<AuthUserLogin> logins =
            await _unitOfWork.AuthUserLogins.GetByUserIdAsync(user.Id, cancellationToken: cancellationToken);
        AuthUserLogin? entry = logins.SingleOrDefault(l =>
            l.UserId == user.Id &&
            l.LoginProvider.Equals(loginProvider, StringComparison.Ordinal) &&
            l.ProviderKey.Equals(providerKey, StringComparison.Ordinal));

        if (entry != null)
        {
            await _unitOfWork.AuthUserLogins.RemoveAsync(entry, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<IList<UserLoginInfo>> GetLoginsAsync(AuthUser user, CancellationToken cancellationToken)
    {
        IReadOnlyList<AuthUserLogin> logins =
            await _unitOfWork.AuthUserLogins.GetByUserIdAsync(user.Id, cancellationToken: cancellationToken);
        return logins.Select(l => new UserLoginInfo(l.LoginProvider, l.ProviderKey, l.ProviderDisplayName)).ToList();
    }

    /// <inheritdoc />
    public async Task<AuthUser?> FindByLoginAsync(
        string loginProvider,
        string providerKey,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<AuthUserLogin> logins =
            await _unitOfWork.AuthUserLogins.GetAllAsync(cancellationToken: cancellationToken);
        AuthUserLogin? userLogin = logins.SingleOrDefault(l =>
            l.LoginProvider.Equals(loginProvider, StringComparison.Ordinal) &&
            l.ProviderKey.Equals(providerKey, StringComparison.Ordinal));

        if (userLogin == null)
        {
            return null;
        }

        return await _unitOfWork.AuthUsers.GetByIdAsync(userLogin.UserId, cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task SetPasswordHashAsync(AuthUser user, string? passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetPasswordHashAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PasswordHash);
    }

    /// <inheritdoc />
    public Task<bool> HasPasswordAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PasswordHash != null);
    }

    /// <inheritdoc />
    public Task SetSecurityStampAsync(AuthUser user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetSecurityStampAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.SecurityStamp);
    }

    /// <inheritdoc />
    public Task SetEmailAsync(AuthUser user, string? email, CancellationToken cancellationToken)
    {
        user.Email = email;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetEmailAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.Email);
    }

    /// <inheritdoc />
    public Task<bool> GetEmailConfirmedAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.EmailConfirmed);
    }

    /// <inheritdoc />
    public Task SetEmailConfirmedAsync(AuthUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<AuthUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        return await _unitOfWork.AuthUsers.GetByEmailWithLocalChangesAsync(normalizedEmail, cancellationToken);
    }

    /// <inheritdoc />
    public Task<string?> GetNormalizedEmailAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.NormalizedEmail);
    }

    /// <inheritdoc />
    public Task SetNormalizedEmailAsync(AuthUser user, string? normalizedEmail, CancellationToken cancellationToken)
    {
        user.NormalizedEmail = normalizedEmail;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<DateTimeOffset?> GetLockoutEndDateAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.LockoutEnd);
    }

    /// <inheritdoc />
    public Task SetLockoutEndDateAsync(AuthUser user, DateTimeOffset? lockoutEnd, CancellationToken cancellationToken)
    {
        user.LockoutEnd = lockoutEnd;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<int> IncrementAccessFailedCountAsync(AuthUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount++;
        return Task.FromResult(user.AccessFailedCount);
    }

    /// <inheritdoc />
    public Task ResetAccessFailedCountAsync(AuthUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount = 0;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<int> GetAccessFailedCountAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.AccessFailedCount);
    }

    /// <inheritdoc />
    public Task<bool> GetLockoutEnabledAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.LockoutEnabled);
    }

    /// <inheritdoc />
    public Task SetLockoutEnabledAsync(AuthUser user, bool enabled, CancellationToken cancellationToken)
    {
        user.LockoutEnabled = enabled;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SetPhoneNumberAsync(AuthUser user, string? phoneNumber, CancellationToken cancellationToken)
    {
        user.PhoneNumber = phoneNumber;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetPhoneNumberAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PhoneNumber);
    }

    /// <inheritdoc />
    public Task<bool> GetPhoneNumberConfirmedAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PhoneNumberConfirmed);
    }

    /// <inheritdoc />
    public Task SetPhoneNumberConfirmedAsync(AuthUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.PhoneNumberConfirmed = confirmed;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SetTwoFactorEnabledAsync(AuthUser user, bool enabled, CancellationToken cancellationToken)
    {
        user.TwoFactorEnabled = enabled;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> GetTwoFactorEnabledAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.TwoFactorEnabled);
    }

    /// <inheritdoc />
    public async Task SetTokenAsync(
        AuthUser user,
        string loginProvider,
        string name,
        string? value,
        CancellationToken cancellationToken)
    {
        AuthUserToken? token = await FindTokenAsync(user, loginProvider, name, cancellationToken);
        if (token == null)
        {
            await AddUserTokenAsync(
                new() { UserId = user.Id, LoginProvider = loginProvider, Name = name, Value = value },
                cancellationToken);
        }
        else
        {
            token.Value = value;
        }
    }

    /// <inheritdoc />
    public async Task RemoveTokenAsync(
        AuthUser user,
        string loginProvider,
        string name,
        CancellationToken cancellationToken)
    {
        AuthUserToken? entry = await FindTokenAsync(user, loginProvider, name, cancellationToken);
        if (entry != null)
        {
            await RemoveUserTokenAsync(entry, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetTokenAsync(
        AuthUser user,
        string loginProvider,
        string name,
        CancellationToken cancellationToken)
    {
        AuthUserToken? entry = await FindTokenAsync(user, loginProvider, name, cancellationToken);
        return entry?.Value;
    }

    /// <inheritdoc />
    public Task SetAuthenticatorKeyAsync(AuthUser user, string key, CancellationToken cancellationToken)
    {
        return SetTokenAsync(user, InternalLoginProvider, AuthenticatorKeyTokenName, key, cancellationToken);
    }

    /// <inheritdoc />
    public Task<string?> GetAuthenticatorKeyAsync(AuthUser user, CancellationToken cancellationToken)
    {
        return GetTokenAsync(user, InternalLoginProvider, AuthenticatorKeyTokenName, cancellationToken);
    }

    /// <inheritdoc />
    public Task ReplaceCodesAsync(AuthUser user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken)
    {
        string mergedCodes = string.Join(";", recoveryCodes);
        return SetTokenAsync(user, InternalLoginProvider, RecoveryCodeTokenName, mergedCodes, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> RedeemCodeAsync(AuthUser user, string code, CancellationToken cancellationToken)
    {
        string mergedCodes =
            await GetTokenAsync(user, InternalLoginProvider, RecoveryCodeTokenName, cancellationToken) ?? "";
        string[] splitCodes = mergedCodes.Split(';');
        if (splitCodes.Contains(code))
        {
            List<string> updatedCodes = new(splitCodes.Where(s => !s.Equals(code, StringComparison.Ordinal)));
            await ReplaceCodesAsync(user, updatedCodes, cancellationToken);
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public async Task<int> CountCodesAsync(AuthUser user, CancellationToken cancellationToken)
    {
        string mergedCodes = await GetTokenAsync(user, InternalLoginProvider, RecoveryCodeTokenName, cancellationToken)
                                 .ConfigureAwait(false) ??
                             "";
        if (mergedCodes.Length == 0)
        {
            return 0;
        }

        return mergedCodes.AsSpan().Count(';') + 1;
    }

    /// <summary>Find a user token if it exists.</summary>
    /// <param name="user">The token owner.</param>
    /// <param name="loginProvider">The login provider for the token.</param>
    /// <param name="name">The name of the token.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    private async Task<AuthUserToken?> FindTokenAsync(
        AuthUser user,
        string loginProvider,
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserTokens.GetAsync(
            user.Id,
            loginProvider,
            name,
            cancellationToken: cancellationToken);
    }

    /// <summary>Add a new user token.</summary>
    /// <param name="token">The token to be added.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    private async Task AddUserTokenAsync(AuthUserToken token, CancellationToken cancellationToken = default)
    {
        await _unitOfWork.AuthUserTokens.AddAsync(token, cancellationToken);
    }

    /// <summary>Remove a new user token.</summary>
    /// <param name="token">The token to be removed.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    private async Task RemoveUserTokenAsync(AuthUserToken token, CancellationToken cancellationToken = default)
    {
        await _unitOfWork.AuthUserTokens.RemoveAsync(token, cancellationToken);
    }
}