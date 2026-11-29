using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
/// Provides API endpoints for managing authentication roles.
/// </summary>
[EndpointForRefit<IAuthRoleServicePrivate>]
public sealed class AuthRoleEndpoints : IAuthRoleServicePrivateEndpoints
{
    private readonly IAuthRoleServicePrivate _authRoleService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthRoleEndpoints(IAuthRoleServicePrivate authRoleService, JsonSerializerOptions jsonSerializerOptions)
    {
        _authRoleService = authRoleService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenRolesAsync(HttpContext httpContext)
    {
        return (await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRolesAsync(HttpContext httpContext, AuthRoleRequest request)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted),
            async () =>
                (await _authRoleService.GetAuthRolesAsync(request, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRolesPrivateAsync(HttpContext httpContext, AuthRolePrivateRequest request)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted),
            async () => (await _authRoleService.GetAuthRolesPrivateAsync(request, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> UpdateAuthRoleAsync(
        HttpContext httpContext,
        AuthRoleId authRoleId,
        AuthRoleUpdateDto dto)
    {
        return (await _authRoleService.UpdateAuthRoleAsync(authRoleId, dto, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> CreateAuthRoleAsync(HttpContext httpContext, AuthRoleCreateDto dto)
    {
        return (await _authRoleService.CreateAuthRoleAsync(dto, httpContext.RequestAborted)).ToCreatedResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteAuthRoleAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        return (await _authRoleService.DeleteAuthRoleAsync(authRoleId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> UpdateAuthRoleTranslationAsync(
        HttpContext httpContext,
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId,
        AuthRoleTranslationUpdateDto dto)
    {
        return (await _authRoleService.UpdateAuthRoleTranslationAsync(
            authRoleId,
            authRoleTranslationId,
            dto,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> CreateAuthRoleTranslationAsync(
        HttpContext httpContext,
        AuthRoleId authRoleId,
        AuthRoleTranslationCreateDto dto)
    {
        return (await _authRoleService.CreateAuthRoleTranslationAsync(authRoleId, dto, httpContext.RequestAborted))
            .ToCreatedResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteAuthRoleTranslationAsync(
        HttpContext httpContext,
        AuthRoleId authRoleId,
        AuthRoleTranslationId authRoleTranslationId)
    {
        return (await _authRoleService.DeleteAuthRoleTranslationAsync(
            authRoleId,
            authRoleTranslationId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRoleByIdAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted),
            async () =>
                (await _authRoleService.GetAuthRoleByIdAsync(authRoleId, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRoleTranslationsAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted),
            async () => (await _authRoleService.GetAuthRoleTranslationsAsync(authRoleId, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRolesWithTranslationsAsync(
        HttpContext httpContext,
        AuthRolePrivateRequest request)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted),
            async () => (await _authRoleService.GetAuthRolesWithTranslationsAsync(request, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> ExistsAuthRoleWithNameAsync(
        HttpContext httpContext,
        string roleName,
        AuthRoleId? excludedRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleService.GetMaxConcurrencyTokenRolesAsync(httpContext.RequestAborted),
            async () => (await _authRoleService.ExistsAuthRoleWithNameAsync(
                roleName,
                excludedRoleId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthRoleClaimAsync(HttpContext httpContext, AuthRoleId authRoleId, ClaimDto claim)
    {
        return (await _authRoleService.AddAuthRoleClaimAsync(authRoleId, claim, httpContext.RequestAborted))
            .ToCreatedResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveAuthRoleClaimAsync(HttpContext httpContext, AuthRoleId authRoleId, ClaimDto claim)
    {
        return (await _authRoleService.RemoveAuthRoleClaimAsync(authRoleId, claim, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRoleClaimsAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        return (await _authRoleService.GetAuthRoleClaimsAsync(authRoleId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }
}