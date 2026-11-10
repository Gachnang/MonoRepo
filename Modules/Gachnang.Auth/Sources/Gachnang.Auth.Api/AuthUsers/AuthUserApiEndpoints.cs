using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Provides API endpoints for managing authentication users.</summary>
[EndpointForRefit<IAuthUserServiceApi>]
public sealed class AuthUserApiEndpoints : IAuthUserServiceApiEndpoints
{
    private readonly IAuthUserServicePrivate _authUserService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthUserApiEndpoints(IAuthUserServicePrivate authUserService, JsonSerializerOptions jsonSerializerOptions)
    {
        _authUserService = authUserService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> GetCurrentUserAsync(HttpContext httpContext)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () =>
                (await _authUserService.GetCurrentUserAsync(httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetCurrentUserRolesAsync(HttpContext httpContext)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () =>
                (await _authUserService.GetCurrentUserRolesAsync(httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> ChangeOwnPasswordAsync(HttpContext httpContext, AuthUserPasswordChangeDto dto)
    {
        return (await _authUserService.ChangeOwnPasswordAsync(
            dto.CurrentPassword,
            dto.NewPassword,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> SetOwnTwoFactorEnabledAsync(HttpContext httpContext, AuthUserTwoFactorToggleDto dto)
    {
        return (await _authUserService.SetOwnTwoFactorEnabledAsync(dto, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> VerifyOwnTwoFactorTokenAsync(
        HttpContext httpContext,
        AuthUserTwoFactorVerificationDto dto)
    {
        return (await _authUserService.VerifyOwnTwoFactorTokenAsync(
            dto.Provider,
            dto.Token,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> CreateAuthUserAsync(HttpContext httpContext, AuthUserCreateDto dto)
    {
        return (await _authUserService.CreateAuthUserAsync(dto, httpContext.RequestAborted)).ToCreatedResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthUsersAsync(HttpContext httpContext, AuthUserRequest request)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () =>
                (await _authUserService.GetAuthUsersAsync(request, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteAuthUserAsync(HttpContext httpContext, UserId userId)
    {
        return (await _authUserService.DeleteAuthUserAsync(userId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthUserByIdAsync(HttpContext httpContext, UserId userId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () =>
                (await _authUserService.GetAuthUserByIdAsync(userId, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> UpdateAuthUserAsync(HttpContext httpContext, UserId userId, AuthUserUpdateDto dto)
    {
        return (await _authUserService.UpdateAuthUserAsync(userId, dto, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> ExistsAuthUserWithNameAsync(
        HttpContext httpContext,
        string userName,
        UserId? excludedUserId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () => (await _authUserService.ExistsAuthUserWithNameAsync(
                userName,
                excludedUserId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> ExistsAuthUserWithEmailAsync(
        HttpContext httpContext,
        string email,
        UserId? excludedUserId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () => (await _authUserService.ExistsAuthUserWithEmailAsync(
                email,
                excludedUserId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> SendPasswordResetTokenAsync(HttpContext httpContext, UserId userId)
    {
        return (await _authUserService.SendPasswordResetTokenAsync(userId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthUserToRoleAsync(HttpContext httpContext, UserId userId, AuthRoleId authRoleId)
    {
        return (await _authUserService.AddAuthUserToRoleAsync(userId, authRoleId, httpContext.RequestAborted))
            .ToCreatedResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveAuthUserFromRoleAsync(
        HttpContext httpContext,
        UserId userId,
        AuthRoleId authRoleId)
    {
        return (await _authUserService.RemoveAuthUserFromRoleAsync(userId, authRoleId, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthUserWithRolesByIdAsync(HttpContext httpContext, UserId userId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () => (await _authUserService.GetAuthUserWithRolesByIdAsync(userId, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthUserWithRolesAsync(HttpContext httpContext, AuthUserRequest request)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () => (await _authUserService.GetAuthUserWithRolesAsync(request, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenUsersAsync(HttpContext httpContext)
    {
        return (await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> ResetPasswordAsync(HttpContext httpContext, AuthUserPasswordResetDto dto)
    {
        return (await _authUserService.ResetPasswordAsync(
            dto.Email,
            dto.Token,
            dto.NewPassword,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> ConfirmEmailAsync(HttpContext httpContext, UserId userId, string token)
    {
        return (await _authUserService.ConfirmEmailAsync(userId, token, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> SendEmailConfirmationTokenAsync(HttpContext httpContext, UserId userId)
    {
        return (await _authUserService.SendEmailConfirmationTokenAsync(userId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> SetLockoutEnabledAsync(HttpContext httpContext, UserId userId, bool enabled)
    {
        return (await _authUserService.SetLockoutEnabledAsync(userId, enabled, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> ResetLockoutAsync(HttpContext httpContext, UserId userId)
    {
        return (await _authUserService.ResetLockoutAsync(userId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetValidTwoFactorProvidersAsync(HttpContext httpContext, UserId userId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () => (await _authUserService.GetValidTwoFactorProvidersAsync(userId, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> SetTwoFactorEnabledAsync(HttpContext httpContext, UserId userId, bool enabled)
    {
        return (await _authUserService.SetTwoFactorEnabledAsync(userId, enabled, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthUserToTenantAsync(HttpContext httpContext, UserId userId, TenantId tenantId)
    {
        return (await _authUserService.AddAuthUserToTenantAsync(userId, tenantId, httpContext.RequestAborted))
            .ToCreatedResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveAuthUserFromTenantAsync(HttpContext httpContext, UserId userId, TenantId tenantId)
    {
        return (await _authUserService.RemoveAuthUserFromTenantAsync(userId, tenantId, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthUserTenantsAsync(HttpContext httpContext, UserId userId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authUserService.GetMaxConcurrencyTokenUsersAsync(httpContext.RequestAborted),
            async () =>
                (await _authUserService.GetAuthUserTenantsAsync(userId, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthRoleToAuthUserInTenantAsync(
        HttpContext httpContext,
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId)
    {
        return (await _authUserService.AddAuthRoleToAuthUserInTenantAsync(
            userId,
            tenantId,
            authRoleId,
            httpContext.RequestAborted)).ToCreatedResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveAuthRoleFromAuthUserInTenantAsync(
        HttpContext httpContext,
        UserId userId,
        TenantId tenantId,
        AuthRoleId authRoleId)
    {
        return (await _authUserService.RemoveAuthRoleFromAuthUserInTenantAsync(
            userId,
            tenantId,
            authRoleId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> SetUserClaimAsync(HttpContext httpContext, UserId userId, ClaimDto claim)
    {
        return (await _authUserService.SetUserClaimAsync(userId, claim, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveUserClaimAsync(HttpContext httpContext, UserId userId, ClaimDto claim)
    {
        return (await _authUserService.RemoveUserClaimAsync(userId, claim, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }
}
