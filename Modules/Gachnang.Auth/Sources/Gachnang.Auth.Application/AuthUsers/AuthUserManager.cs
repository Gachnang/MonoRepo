using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Gachnang.Auth.AuthUsers;

internal sealed class AuthUserManager : UserManager<AuthUser>, IAuthUserManager
{
    private readonly IAuthEmailSender _emailSender;

    private readonly ILookupNormalizer _lookupNormalizer;
    private readonly IAuthUserStore _store;
    private readonly IAuthUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the <see cref="AuthUserManager" /> class.</summary>
    /// <param name="store">The user store.</param>
    /// <param name="optionsAccessor">The accessor used to access the <see cref="IdentityOptions" />.</param>
    /// <param name="passwordHasher">The password hashing implementation to use when saving passwords.</param>
    /// <param name="userValidators">A collection of <see cref="IUserValidator{TUser}" /> to validate users against.</param>
    /// <param name="passwordValidators">
    ///     A collection of <see cref="IPasswordValidator{TUser}" /> to validate passwords
    ///     against.
    /// </param>
    /// <param name="keyNormalizer">The <see cref="ILookupNormalizer" /> to use when generating index keys for users.</param>
    /// <param name="errors">The <see cref="IdentityErrorDescriber" /> used to provider error messages.</param>
    /// <param name="services">The <see cref="IServiceProvider" /> used to resolve services.</param>
    /// <param name="logger">The logger used to log messages, warnings and errors.</param>
    /// <param name="unitOfWork">The unit of work used for the domain-style queries and assignments.</param>
    /// <param name="emailSender">The sender used to deliver the generated tokens.</param>
    public AuthUserManager(
        IAuthUserStore store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<AuthUser> passwordHasher,
        IEnumerable<IUserValidator<AuthUser>> userValidators,
        IEnumerable<IPasswordValidator<AuthUser>> passwordValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILogger<AuthUserManager> logger,
        IAuthUnitOfWork unitOfWork,
        IAuthEmailSender emailSender) : base(
        store,
        optionsAccessor,
        passwordHasher,
        userValidators,
        passwordValidators,
        keyNormalizer,
        errors,
        services,
        logger)
    {
        _store = store;
        _lookupNormalizer = keyNormalizer;
        _unitOfWork = unitOfWork;
        _emailSender = emailSender;
    }

    /// <inheritdoc cref="IAuthUserManager.SupportsQueryableUsers" />
    public override bool SupportsQueryableUsers => false;

    /// <summary>Gets a list of user-tenant associations for the specified user.</summary>
    public Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsAsync(
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        return _store.GetUserTenantsAsync(user, cancellationToken);
    }

    /// <summary>Gets a list of user-tenant associations for the specified tenant.</summary>
    public Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsAsync(
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        return _store.GetUserTenantsAsync(authTenant, cancellationToken);
    }

    /// <summary>Gets the user-tenant association for the specified user and tenant.</summary>
    public Task<AuthUserTenant?> GetUserTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        return _store.GetUserTenantAsync(user, authTenant, cancellationToken);
    }

    /// <summary>Associates a user with a tenant.</summary>
    public async Task<IdentityResult> AddUserToTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        AuthUserTenant? existing = await _store.GetUserTenantAsync(user, authTenant, cancellationToken);
        if (existing != null && !existing.IsDeleted)
        {
            Logger.LogDebug(
                "User {UserId} is already in tenant {TenantId} and cannot be added again",
                user.Id,
                authTenant.Id.Value);
            return IdentityResult.Failed(UserAlreadyInTenant());
        }

        await _store.AddUserToTenantAsync(user, authTenant, cancellationToken);
        return IdentityResult.Success;
    }

    /// <summary>Removes a user from a tenant.</summary>
    public async Task<IdentityResult> RemoveUserFromTenantAsync(
        AuthUser user,
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        AuthUserTenant? existing = await _store.GetUserTenantAsync(user, authTenant, cancellationToken);
        if (existing == null || existing.IsDeleted)
        {
            Logger.LogDebug(
                "User {UserId} is not in tenant {TenantId} and cannot be removed",
                user.Id,
                authTenant.Id.Value);
            return IdentityResult.Failed(UserNotInTenant());
        }

        await _store.RemoveUserFromTenantAsync(user, authTenant, cancellationToken);
        return IdentityResult.Success;
    }

    /// <summary>Gets the roles associated with the specified user-tenant association.</summary>
    public Task<IReadOnlyList<AuthRole>> GetRolesForUserTenantAsync(
        AuthUserTenant userTenant,
        CancellationToken cancellationToken = default)
    {
        return _store.GetRolesForUserTenantAsync(userTenant, cancellationToken);
    }

    /// <summary>Adds the role to the specified user-tenant association.</summary>
    public async Task<IdentityResult> AddRoleToUserTenantAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuthRole> roles = await _store.GetRolesForUserTenantAsync(userTenant, cancellationToken);
        foreach (AuthRole r in roles)
        {
            if (r.Id == role.Id && !r.IsDeleted)
            {
                Logger.LogDebug(
                    "UserTenant {AuthUserTenantId} is already in role {AuthRoleId}",
                    userTenant.Id.Value,
                    role.Id);
                return IdentityResult.Failed(ErrorDescriber.UserAlreadyInRole(role.Name));
            }
        }

        await _store.AddRoleToUserTenantAsync(userTenant, role, cancellationToken);
        return IdentityResult.Success;
    }

    /// <summary>Removes the role from the specified user-tenant association.</summary>
    public async Task<IdentityResult> RemoveRoleFromUserTenantAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        bool isInRole = await _store.IsUserTenantInRoleAsync(userTenant, role, cancellationToken);
        if (!isInRole)
        {
            Logger.LogDebug("UserTenant {AuthUserTenantId} is not in role {AuthRoleId}", userTenant.Id.Value, role.Id);
            return IdentityResult.Failed(ErrorDescriber.UserNotInRole(role.Name));
        }

        await _store.RemoveRoleFromUserTenantAsync(userTenant, role, cancellationToken);
        return IdentityResult.Success;
    }

    /// <summary>Returns a flag indicating whether the specified user-tenant association is a member of the given role.</summary>
    public Task<bool> IsUserTenantInRoleAsync(
        AuthUserTenant userTenant,
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        return _store.IsUserTenantInRoleAsync(userTenant, role, cancellationToken);
    }

    /// <summary>Returns a list of user-tenant associations who are members of the given role.</summary>
    public Task<IReadOnlyList<AuthUserTenant>> GetUserTenantsInRoleAsync(
        AuthRole role,
        CancellationToken cancellationToken = default)
    {
        return _store.GetUserTenantsInRoleAsync(role, cancellationToken);
    }

    /// <inheritdoc />
    public Task<AuthUser?> GetAuthUserByIdAsync(
        UserId userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return _unitOfWork.AuthUsers.GetByIdAsync(userId.Value, asNoTracking, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<AuthUser>> GetAuthUsersAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUsers.GetPagedListAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAuthUserWithNameAsync(
        string userName,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        // the name index is globally unique and not filtered, so any existing user keeps the name taken
        using (_unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
            {
                AuthUser? user = await _unitOfWork.AuthUsers.GetByUserNameAsync(
                    _lookupNormalizer.NormalizeName(userName),
                    true,
                    cancellationToken);
                return IsOtherUser(user, excludedUserId);
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAuthUserWithEmailAsync(
        string email,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        // the email index is globally unique and not filtered, so any existing user keeps the email taken
        using (_unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
            {
                AuthUser? user = await _unitOfWork.AuthUsers.GetByEmailAsync(
                    _lookupNormalizer.NormalizeEmail(email),
                    true,
                    cancellationToken);
                return IsOtherUser(user, excludedUserId);
            }
        }
    }

    /// <inheritdoc />
    public Task<long?> GetMaxConcurrencyTokenUsersAsync(CancellationToken cancellationToken = default)
    {
        return _unitOfWork.AuthUsers.GetMaxConcurrencyTokenAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserRole> AddAuthUserToRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // before we add the role, we need to check if the assignment already exists and is just soft-deleted
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            AuthUserRole? userRole = await _unitOfWork.AuthUserRoles.GetByUserIdAndRoleIdWithLocalChangesAsync(
                userId.Value,
                authRoleId.Value,
                cancellationToken);
            if (userRole != null)
            {
                // already assigned, an update would only bump the concurrency token
                if (!userRole.IsDeleted)
                {
                    return userRole;
                }

                userRole.Undelete();
                return await _unitOfWork.AuthUserRoles.UpdateAsync(userRole, cancellationToken);
            }

            return await _unitOfWork.AuthUserRoles.AddAsync(
                new() { UserId = userId.Value, RoleId = authRoleId.Value },
                cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<AuthUserRole?> RemoveAuthUserFromRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        AuthUserRole? userRole = await _unitOfWork.AuthUserRoles.GetByUserIdAndRoleIdWithLocalChangesAsync(
            userId.Value,
            authRoleId.Value,
            cancellationToken);
        if (userRole == null)
        {
            return null;
        }

        return await _unitOfWork.AuthUserRoles.RemoveAsync(userRole, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetAuthRolesByUserIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserRoles.GetRolesByUserIdWithLocalChangesAsync(userId.Value, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<UserId, IReadOnlyList<AuthRole>>> GetAuthRolesByUserIdsAsync(
        IReadOnlyCollection<UserId> userIds,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<(Guid UserId, AuthRole Role)> pairs = await _unitOfWork.AuthUserRoles.GetRolesByUserIdsAsync(
            [.. userIds.Select(userId => userId.Value)],
            true,
            cancellationToken);

        return pairs
            .GroupBy(pair => pair.UserId)
            .ToDictionary(
                group => new UserId(group.Key),
                group => (IReadOnlyList<AuthRole>)group.Select(pair => pair.Role).ToList());
    }

    /// <inheritdoc />
    public async Task<IdentityResult> SendPasswordResetTokenAsync(
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        string token = await GeneratePasswordResetTokenAsync(user);
        return await _emailSender.SendPasswordResetTokenAsync(user, token, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IdentityResult> SendEmailConfirmationTokenAsync(
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        string token = await GenerateEmailConfirmationTokenAsync(user);
        return await _emailSender.SendEmailConfirmationTokenAsync(user, token, cancellationToken);
    }

    private static IdentityError UserNotInTenant()
    {
        return new()
        {
            Code = nameof(UserNotInTenant),
            // TODO: Localize this message
            Description = "The user is not associated with the specified tenant.",
        };
    }

    private static IdentityError UserAlreadyInTenant()
    {
        return new()
        {
            Code = nameof(UserAlreadyInTenant),
            // TODO: Localize this message
            Description = "The user is already associated with the specified tenant.",
        };
    }

    private static bool IsOtherUser(AuthUser? user, UserId? excludedUserId)
    {
        return user is not null && (excludedUserId is null || new UserId(user.Id) != excludedUserId.Value);
    }
}
