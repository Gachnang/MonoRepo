using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using FluentValidation.Results;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthUsers;

internal sealed class AuthUserService : IAuthUserServicePrivate
{
    private readonly IAuthRoleManager _authRoleManager;
    private readonly IAuthTenantManager _authTenantManager;
    private readonly AuthUserCreateDtoValidator _authUserCreateDtoValidator;
    private readonly IAuthUserManager _authUserManager;
    private readonly AuthUserUpdateDtoValidator _authUserUpdateDtoValidator;
    private readonly IAuthenticationState _authenticationState;
    private readonly ClaimDtoValidator _claimDtoValidator;
    private readonly ILogger<AuthUserService> _logger;
    private readonly IAuthUnitOfWork _unitOfWork;

    public AuthUserService(
        IAuthenticationState authenticationState,
        IAuthUserManager authUserManager,
        IAuthRoleManager authRoleManager,
        IAuthTenantManager authTenantManager,
        IAuthUnitOfWork unitOfWork,
        AuthUserCreateDtoValidator authUserCreateDtoValidator,
        AuthUserUpdateDtoValidator authUserUpdateDtoValidator,
        ClaimDtoValidator claimDtoValidator,
        ILogger<AuthUserService> logger)
    {
        _authenticationState = authenticationState;
        _authUserManager = authUserManager;
        _authRoleManager = authRoleManager;
        _authTenantManager = authTenantManager;
        _unitOfWork = unitOfWork;
        _authUserCreateDtoValidator = authUserCreateDtoValidator;
        _authUserUpdateDtoValidator = authUserUpdateDtoValidator;
        _claimDtoValidator = claimDtoValidator;
        _logger = logger;
    }

    /// <summary>The one problem every failed password reset produces: it must not reveal whether an email belongs to a user.</summary>
    private static Problem ResetPasswordFailedProblem { get; } = new()
    {
        Title = "Could not reset the password", Detail = "The token is invalid or expired.",
    };

    /// <summary>
    ///     The one problem every failed e-mail confirmation produces: it must not reveal whether a user id belongs to a
    ///     user.
    /// </summary>
    private static Problem ConfirmEmailFailedProblem { get; } = new()
    {
        Title = "Could not confirm the email", Detail = "The token is invalid or expired.",
    };

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> GetAuthUserByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        return user == null ? NotFoundProblem.Instance : AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "13 lines over the limit of 60; the standard service flow (authorize, validate, tenant guard, act in UoW creating the user and its tenant membership in one transaction, log, map) for one user.")]
    public async Task<Result<AuthUserDto, Problem>> CreateAuthUserAsync(
        AuthUserCreateDto authUserCreateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Create,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authUserCreateDtoValidator.ValidateServerAsync(
            authUserCreateDto,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // without a tenant membership the new user is hidden by the tenant query filter from every read
        if (_authenticationState.TenantId is not { } memberTenantId)
        {
            return new Problem
            {
                Title = "Could not create the user",
                Detail = "The caller has no active tenant to own the new user.",
            };
        }

        AuthTenant? memberTenant = await _authTenantManager.GetTenantByIdAsync(memberTenantId, true, cancellationToken);
        if (memberTenant == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        AuthUser user = AuthUserMapper.ToEntity(authUserCreateDto);
        // the membership is written in the same transaction and needs the key before the database would generate it
        user.Id = Guid.NewGuid();
        user.NormalizedUserName = _authUserManager.NormalizeName(user.UserName);
        user.NormalizedEmail = _authUserManager.NormalizeEmail(user.Email);

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult createResult = await _authUserManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not create the user",
                    Detail = string.Join("\n", createResult.Errors.Select(e => e.Description)),
                };
            }

            IdentityResult memberResult
                = await _authUserManager.AddUserToTenantAsync(user, memberTenant, cancellationToken);
            if (!memberResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not add the user to the tenant",
                    Detail = string.Join("\n", memberResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthUser with id {AuthUserId} got created", user.Id);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> UpdateAuthUserAsync(
        UserId userId,
        AuthUserUpdateDto authUserUpdateDto,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult validationResult = await _authUserUpdateDtoValidator.ValidateServerAsync(
            authUserUpdateDto,
            userId,
            this,
            cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationProblem();
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // validation Concurrency Token
        if (user.ConcurrencyToken != authUserUpdateDto.ConcurrencyToken)
        {
            return ConcurrencyProblem.Instance;
        }

        // act: the email is not part of the update dto, it stays set at creation and is only ever confirmed by the logged in user itself with a token
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            AuthUserMapper.ApplyOnEntity(authUserUpdateDto, user);
            user.NormalizedUserName = _authUserManager.NormalizeName(user.UserName);

            IdentityResult updateResult = await _authUserManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not update the user",
                    Detail = string.Join("\n", updateResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthUser with id {AuthUserId} got updated", user.Id);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> DeleteAuthUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Delete,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult deleteResult = await _authUserManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not delete the user",
                    Detail = string.Join("\n", deleteResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthUser with id {AuthUserId} got deleted", user.Id);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthUserDto>, Problem>> GetAuthUsersAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        PagedResult<AuthUser> users = await _authUserManager.GetAuthUsersAsync(request, cancellationToken);
        return users.Map(AuthUserMapper.ToDto);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsAuthUserWithNameAsync(
        string userName,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authUserManager.ExistsAuthUserWithNameAsync(userName, excludedUserId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ExistsAuthUserWithEmailAsync(
        string email,
        UserId? excludedUserId = null,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authUserManager.ExistsAuthUserWithEmailAsync(email, excludedUserId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> SendPasswordResetTokenAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // no authorization, the token sent to the registered email is the proof that the caller is allowed to reset the password

        // the flow runs without a tenant scope, so the tenant filter must not hide the user
        using IDisposable _ = _unitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            // answer like a known user: the flow must not reveal whether an id belongs to one
            return true;
        }

        IdentityResult sent = await _authUserManager.SendPasswordResetTokenAsync(user, cancellationToken);
        if (!sent.Succeeded)
        {
            return new Problem
            {
                Title = "Could not send the password reset token",
                Detail = string.Join("; ", sent.Errors.Select(e => e.Description)),
            };
        }

        _logger.LogInformation("Password reset token got sent to AuthUser with id {AuthUserId}", user.Id);
        return true;
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserWithRolesDto, Problem>> AddAuthUserToRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization - granting a role needs its own right next to the member administration one
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Problem? grantProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Create,
            cancellationToken);
        if (grantProblem != null)
        {
            return grantProblem;
        }

        // validate entities exist
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            true,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        // act
        IReadOnlyList<AuthRole> roles;
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            await _authUserManager.AddAuthUserToRoleAsync(userId, authRoleId, cancellationToken);

            // the role read runs inside the transaction so the response never uses a stale value
            roles = await _authUserManager.GetAuthRolesByUserIdAsync(userId, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "AuthUser with id {AuthUserId} got added to global role {AuthRoleId}",
            user.Id,
            authRoleId.Value);
        return AuthUserMapper.ToWithRolesDto(user, roles);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserWithRolesDto, Problem>> RemoveAuthUserFromRoleAsync(
        UserId userId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization - revoking a role needs its own right next to the member administration one
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Problem? revokeProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Delete,
            cancellationToken);
        if (revokeProblem != null)
        {
            return revokeProblem;
        }

        // validate entities exist
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            true,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        // act
        IReadOnlyList<AuthRole> roles;
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            AuthUserRole? removed
                = await _authUserManager.RemoveAuthUserFromRoleAsync(userId, authRoleId, cancellationToken);
            if (removed == null)
            {
                return NotFoundProblem.Instance;
            }

            // the role read runs inside the transaction so the response never uses a stale value
            roles = await _authUserManager.GetAuthRolesByUserIdAsync(userId, cancellationToken);

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "AuthUser with id {AuthUserId} got removed from global role {AuthRoleId}",
            user.Id,
            authRoleId.Value);
        return AuthUserMapper.ToWithRolesDto(user, roles);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserWithRolesDto, Problem>> GetAuthUserWithRolesByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        IReadOnlyList<AuthRole> roles = await _authUserManager.GetAuthRolesByUserIdAsync(userId, cancellationToken);
        return AuthUserMapper.ToWithRolesDto(user, roles);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuthUserWithRolesDto>, Problem>> GetAuthUserWithRolesAsync(
        AuthUserRequest request,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        PagedResult<AuthUser> users = await _authUserManager.GetAuthUsersAsync(request, cancellationToken);
        IReadOnlyCollection<UserId> userIds = [.. users.Data.Select(user => new UserId(user.Id))];
        IReadOnlyDictionary<UserId, IReadOnlyList<AuthRole>> rolesByUserId
            = await _authUserManager.GetAuthRolesByUserIdsAsync(userIds, cancellationToken);

        List<AuthUserWithRolesDto> dtos =
        [
            .. users.Data.Select(user => AuthUserMapper.ToWithRolesDto(
                user,
                rolesByUserId.TryGetValue(
                    new(user.Id),
                    out IReadOnlyList<AuthRole>? roles)
                    ? roles
                    : [])),
        ];

        return new PagedResult<AuthUserWithRolesDto>(users.TotalCount, dtos);
    }

    /// <inheritdoc />
    public async Task<Result<long?, Problem>> GetMaxConcurrencyTokenUsersAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await _authUserManager.GetMaxConcurrencyTokenUsersAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        // authorization - any authenticated user can get its own user
        if (!_authenticationState.IsAuthenticated || _authenticationState.UserId is not { } userId)
        {
            return UnauthorizedProblem.Instance;
        }

        // act
        AuthUser? user;
        using (_unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        }

        return user == null ? NotFoundProblem.Instance : AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthRoleDto>, Problem>> GetCurrentUserRolesAsync(
        CancellationToken cancellationToken = default)
    {
        // authorization - any authenticated user can get its own roles
        if (!_authenticationState.IsAuthenticated || _authenticationState.UserId is not { } userId)
        {
            return UnauthorizedProblem.Instance;
        }

        // act
        List<AuthRole> roles = [.. await _authUserManager.GetAuthRolesByUserIdAsync(userId, cancellationToken)];

        // the active tenant of the caller adds its scoped roles, when there is one
        if (_authenticationState.TenantId is { } tenantId)
        {
            AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(tenantId, true, cancellationToken);
            AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
            if (tenant != null && user != null)
            {
                AuthUserTenant? userTenant = await _authUserManager.GetUserTenantAsync(user, tenant, cancellationToken);
                if (userTenant != null)
                {
                    roles.AddRange(await _authUserManager.GetRolesForUserTenantAsync(userTenant, cancellationToken));
                }
            }
        }

        return roles.DistinctBy(role => role.Id).Select(AuthRoleMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> ChangeOwnPasswordAsync(
        AuthUserPasswordChangeDto dto,
        CancellationToken cancellationToken = default)
    {
        string currentPassword = dto.CurrentPassword;
        string newPassword = dto.NewPassword;
        // authorization - any authenticated user can change its own password
        if (!_authenticationState.IsAuthenticated || _authenticationState.UserId is not { } userId)
        {
            return UnauthorizedProblem.Instance;
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult changeResult
                = await _authUserManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!changeResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not change the password",
                    Detail = string.Join("\n", changeResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("Password of AuthUser with id {AuthUserId} got changed", user.Id);
        return true;
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> SetOwnTwoFactorEnabledAsync(
        AuthUserTwoFactorToggleDto dto,
        CancellationToken cancellationToken = default)
    {
        // authorization - every authenticated user can set enable or disable their own second factor, no right is required
        if (!_authenticationState.IsAuthenticated || !_authenticationState.UserId.HasValue)
        {
            return UnauthorizedProblem.Instance;
        }

        UserId userId = _authenticationState.UserId.Value;

        // disabling the second factor has to be proven with the current password, a hijacked session must not be able to disarm it
        if (!dto.Enabled)
        {
            AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
            if (user == null)
            {
                return NotFoundProblem.Instance;
            }

            if (string.IsNullOrEmpty(dto.CurrentPassword) ||
                !await _authUserManager.CheckPasswordAsync(user, dto.CurrentPassword))
            {
                // the caller is authenticated, so this is a wrong input value and not missing authentication (401 would
                // make clients re-authenticate or refresh their token)
                return new ValidationProblem
                {
                    Detail = "The current password is not correct.",
                    Errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
                    {
                        [nameof(AuthUserTwoFactorToggleDto.CurrentPassword)] =
                        [
                            "The current password is required to disable two-factor authentication.",
                        ],
                    },
                };
            }
        }

        return await SetTwoFactorEnabledInternalAsync(userId, dto.Enabled, cancellationToken);
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Only 1 line over the limit of 60; the token-based reset flow (tenant filter off, email normalization, lookup, password reset and lockout cleanup in one UoW) must answer an unknown email exactly like a failed token, so the single linear flow reads best as one method.")]
    public async Task<Result<bool, Problem>> ResetPasswordAsync(
        AuthUserPasswordResetDto dto,
        CancellationToken cancellationToken = default)
    {
        string email = dto.Email;
        string token = dto.Token;
        string newPassword = dto.NewPassword;
        // no authorization, the token is the proof that the user is allowed to reset the password

        // the flow runs without a tenant scope, so the tenant filter must not hide the user
        using IDisposable _ = _unitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        // validation
        string? normalizedEmail = _authUserManager.NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            return NotFoundProblem.Instance;
        }

        // load user by its email, the reset flow does not know the user id
        AuthUser? user = await _authUserManager.FindByEmailAsync(normalizedEmail);
        if (user == null)
        {
            return ResetPasswordFailedProblem;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult resetResult = await _authUserManager.ResetPasswordAsync(user, token, newPassword);
            if (!resetResult.Succeeded)
            {
                // an unknown email and an invalid token fail the same way: the flow must not reveal whether an email belongs to a user
                return ResetPasswordFailedProblem;
            }

            // a lockout from failed logins must not survive the successful reset
            IdentityResult accessFailedResult = await _authUserManager.ResetAccessFailedCountAsync(user);
            if (!accessFailedResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not reset the lockout",
                    Detail = string.Join("\n", accessFailedResult.Errors.Select(e => e.Description)),
                };
            }

            IdentityResult lockoutEndResult = await _authUserManager.SetLockoutEndDateAsync(user, null);
            if (!lockoutEndResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not reset the lockout",
                    Detail = string.Join("\n", lockoutEndResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("Password of AuthUser with id {AuthUserId} got reset", user.Id);
        return true;
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> ConfirmEmailAsync(
        UserId userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        // no authorization, the token is the proof that the user is allowed to confirm the email

        // the flow runs without a tenant scope, so the tenant filter must not hide the user
        using IDisposable _ = _unitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return ConfirmEmailFailedProblem;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult confirmResult = await _authUserManager.ConfirmEmailAsync(user, token);
            if (!confirmResult.Succeeded)
            {
                return ConfirmEmailFailedProblem;
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("Email of AuthUser with id {AuthUserId} got confirmed", user.Id);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> SendEmailConfirmationTokenAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // no authorization, the token sent to the registered email is the proof that the caller is allowed to confirm the email

        using IDisposable _ = _unitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null || user.EmailConfirmed)
        {
            // answer like a user waiting for its token: the flow must not reveal whether an id exists or is already confirmed
            return true;
        }

        IdentityResult sent = await _authUserManager.SendEmailConfirmationTokenAsync(user, cancellationToken);
        if (!sent.Succeeded)
        {
            // TODO: Localize the error message
            return new Problem
            {
                Title = "Could not send the email confirmation token",
                Detail = string.Join("; ", sent.Errors.Select(e => e.Description)),
            };
        }

        _logger.LogInformation("Email confirmation token got sent to AuthUser with id {AuthUserId}", user.Id);
        return true;
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> SetLockoutEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult result = await _authUserManager.SetLockoutEnabledAsync(user, enabled);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not set the lockout",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> ResetLockoutAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult accessFailedResult = await _authUserManager.ResetAccessFailedCountAsync(user);
            if (!accessFailedResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not reset the lockout",
                    Detail = string.Join("\n", accessFailedResult.Errors.Select(e => e.Description)),
                };
            }

            IdentityResult lockoutEndResult = await _authUserManager.SetLockoutEndDateAsync(user, null);
            if (!lockoutEndResult.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not reset the lockout",
                    Detail = string.Join("\n", lockoutEndResult.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("Lockout of AuthUser with id {AuthUserId} got reset", user.Id);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<string>, Problem>> GetValidTwoFactorProvidersAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        IList<string> providers = await _authUserManager.GetValidTwoFactorProvidersAsync(user);
        return providers.AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<Result<bool, Problem>> VerifyOwnTwoFactorTokenAsync(
        AuthUserTwoFactorVerificationDto dto,
        CancellationToken cancellationToken = default)
    {
        string provider = dto.Provider;
        string token = dto.Token;
        // authorization - every authenticated user verifies its own second factor, no right is required
        if (!_authenticationState.IsAuthenticated || _authenticationState.UserId is not { } userId)
        {
            return UnauthorizedProblem.Instance;
        }

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        return await _authUserManager.VerifyTwoFactorTokenAsync(user, provider, token);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> SetTwoFactorEnabledAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        return await SetTwoFactorEnabledInternalAsync(userId, enabled, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> AddAuthUserToTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Problem? tenantProblem = await ValidateTenantAccessAsync(tenantId, cancellationToken);
        if (tenantProblem != null)
        {
            return tenantProblem;
        }

        // validate entities exist
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(tenantId, true, cancellationToken);
        if (tenant == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult result = await _authUserManager.AddUserToTenantAsync(user, tenant, cancellationToken);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not add the user to the tenant",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "AuthUser with id {AuthUserId} got added to tenant {TenantId}",
            user.Id,
            tenant.Id.Value);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> RemoveAuthUserFromTenantAsync(
        UserId userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Problem? tenantProblem = await ValidateTenantAccessAsync(tenantId, cancellationToken);
        if (tenantProblem != null)
        {
            return tenantProblem;
        }

        // validate entities exist
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(tenantId, true, cancellationToken);
        if (tenant == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult result = await _authUserManager.RemoveUserFromTenantAsync(user, tenant, cancellationToken);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not remove the user from the tenant",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "AuthUser with id {AuthUserId} got removed from tenant {TenantId}",
            user.Id,
            tenant.Id.Value);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthTenantDto>, Problem>> GetAuthUserTenantsAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Read,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // act
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        IReadOnlyList<AuthUserTenant>
            associations = await _authUserManager.GetUserTenantsAsync(user, cancellationToken);
        IReadOnlyList<TenantId> tenantIds = [.. associations.Select(association => association.TenantId)];
        IReadOnlyList<AuthTenant> tenants
            = await _authTenantManager.GetTenantByIdsAsync(tenantIds, true, cancellationToken);
        return tenants.Select(AuthTenantMapper.ToDto).ToList();
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "18 lines over the limit of 60; checks the member-administration right and the separate grant right, validates tenant access and the user, tenant, membership and role, then adds the role in one UoW; the two right checks are deliberately adjacent.")]
    public async Task<Result<AuthUserDto, Problem>> AddAuthRoleToAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization - granting a role needs its own right next to the member administration one
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Problem? grantProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Create,
            cancellationToken);
        if (grantProblem != null)
        {
            return grantProblem;
        }

        Problem? tenantProblem = await ValidateTenantAccessAsync(tenantId, cancellationToken);
        if (tenantProblem != null)
        {
            return tenantProblem;
        }

        // validate entities exist and the user belongs to the tenant
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(tenantId, true, cancellationToken);
        if (tenant == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthUserTenant? userTenant = await _authUserManager.GetUserTenantAsync(user, tenant, cancellationToken);
        if (userTenant == null)
        {
            return NotFoundProblem.Instance;
        }

        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            true,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult result = await _authUserManager.AddRoleToUserTenantAsync(
                userTenant,
                roleResult.Value,
                cancellationToken);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not add the role to the user in the tenant",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "AuthUser with id {AuthUserId} got added to role {AuthRoleId} in tenant {TenantId}",
            user.Id,
            authRoleId.Value,
            tenant.Id.Value);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "18 lines over the limit of 60; the mirror of the add flow: member-administration and revoke right checks, tenant access validation and entity checks, then removes the role in one UoW; the two right checks are deliberately adjacent.")]
    public async Task<Result<AuthUserDto, Problem>> RemoveAuthRoleFromAuthUserInTenantAsync(
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId,
        CancellationToken cancellationToken = default)
    {
        // authorization - revoking a role needs its own right next to the member administration one
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        Problem? revokeProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthRoleRights.Delete,
            cancellationToken);
        if (revokeProblem != null)
        {
            return revokeProblem;
        }

        Problem? tenantProblem = await ValidateTenantAccessAsync(tenantId, cancellationToken);
        if (tenantProblem != null)
        {
            return tenantProblem;
        }

        // validate entities exist and the user belongs to the tenant
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthTenant? tenant = await _authTenantManager.GetTenantByIdAsync(tenantId, true, cancellationToken);
        if (tenant == null)
        {
            return NotFoundProblem.Instance;
        }

        AuthUserTenant? userTenant = await _authUserManager.GetUserTenantAsync(user, tenant, cancellationToken);
        if (userTenant == null)
        {
            return NotFoundProblem.Instance;
        }

        Result<AuthRole, Problem> roleResult = await _authRoleManager.GetAuthRoleByIdAsync(
            authRoleId,
            true,
            cancellationToken);
        if (roleResult.IsFaulted)
        {
            return roleResult.Problem;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult result = await _authUserManager.RemoveRoleFromUserTenantAsync(
                userTenant,
                roleResult.Value,
                cancellationToken);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not remove the role from the user in the tenant",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "AuthUser with id {AuthUserId} got removed from role {AuthRoleId} in tenant {TenantId}",
            user.Id,
            authRoleId.Value,
            tenant.Id.Value);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> SetUserClaimAsync(
        UserId userId,
        ClaimDto claim,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult claimValidationResult = await _claimDtoValidator.ValidateAsync(claim, cancellationToken);
        if (!claimValidationResult.IsValid)
        {
            return claimValidationResult.ToValidationProblem();
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        Claim newClaim = new(claim.Type, claim.Value);

        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // the lookup runs inside the transaction so the write below never uses a stale value
            Claim? currentClaim = (await _authUserManager.GetClaimsAsync(user)).FirstOrDefault(current =>
                string.Equals(current.Type, claim.Type, StringComparison.Ordinal));

            IdentityResult result = currentClaim == null
                ? await _authUserManager.AddClaimAsync(user, newClaim)
                : await _authUserManager.ReplaceClaimAsync(user, currentClaim, newClaim);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not set the claim",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthUser with id {AuthUserId} got claim set {ClaimType}", user.Id, claim.Type);
        return AuthUserMapper.ToDto(user);
    }

    /// <inheritdoc />
    public async Task<Result<AuthUserDto, Problem>> RemoveUserClaimAsync(
        UserId userId,
        ClaimDto claim,
        CancellationToken cancellationToken = default)
    {
        // authorization
        Problem? rightProblem = await _authenticationState.ValidateRightAsync(
            AuthRightsPrivate.AuthUsers.Update,
            cancellationToken);
        if (rightProblem != null)
        {
            return rightProblem;
        }

        // validation
        ValidationResult claimValidationResult = await _claimDtoValidator.ValidateAsync(claim, cancellationToken);
        if (!claimValidationResult.IsValid)
        {
            return claimValidationResult.ToValidationProblem();
        }

        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, true, cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            // like SetUserClaimAsync the claim is keyed by its type, so a stale value never hides a real claim
            List<Claim> currentClaims =
            [
                .. (await _authUserManager.GetClaimsAsync(user)).Where(current =>
                    string.Equals(current.Type, claim.Type, StringComparison.Ordinal)),
            ];
            if (currentClaims.Count == 0)
            {
                return NotFoundProblem.Instance;
            }

            IdentityResult result = await _authUserManager.RemoveClaimsAsync(user, currentClaims);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not remove the claim",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        _logger.LogInformation("AuthUser with id {AuthUserId} got claim removed {ClaimType}", user.Id, claim.Type);
        return AuthUserMapper.ToDto(user);
    }

    private async Task<Result<AuthUserDto, Problem>> SetTwoFactorEnabledInternalAsync(
        UserId userId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        // load user
        AuthUser? user = await _authUserManager.GetAuthUserByIdAsync(userId, cancellationToken: cancellationToken);
        if (user == null)
        {
            return NotFoundProblem.Instance;
        }

        // act
        await using (await _unitOfWork.BeginAsync(cancellationToken))
        {
            IdentityResult result = await _authUserManager.SetTwoFactorEnabledAsync(user, enabled);
            if (!result.Succeeded)
            {
                // TODO: Localize the error message
                return new Problem
                {
                    Title = "Could not set the two factor authentication",
                    Detail = string.Join("\n", result.Errors.Select(e => e.Description)),
                };
            }

            await _unitOfWork.CommitAsync(cancellationToken);
        }

        return AuthUserMapper.ToDto(user);
    }

    /// <summary>
    ///     Ensures the caller may manage the given tenant: its own tenant is always allowed, every other one needs the
    ///     right to update tenants, otherwise a member administration right would reach into foreign tenants.
    /// </summary>
    private async Task<Problem?> ValidateTenantAccessAsync(TenantId tenantId, CancellationToken cancellationToken)
    {
        if (_authenticationState.TenantId is { } activeTenantId && activeTenantId == tenantId)
        {
            return null;
        }

        return await _authenticationState.ValidateRightAsync(AuthRightsPrivate.AuthTenants.Update, cancellationToken);
    }
}
