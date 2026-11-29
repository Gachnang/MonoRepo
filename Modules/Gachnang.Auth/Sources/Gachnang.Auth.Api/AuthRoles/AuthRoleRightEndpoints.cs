using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Provides API endpoints for managing authentication role rights.
/// </summary>
[EndpointForRefit<IAuthRoleRightServicePrivate>]
public sealed class AuthRoleRightEndpoints : IAuthRoleRightServicePrivateEndpoints
{
    private readonly IAuthRoleRightServicePrivate _authRoleRightService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthRoleRightEndpoints(
        IAuthRoleRightServicePrivate authRoleRightService,
        JsonSerializerOptions jsonSerializerOptions)
    {
        _authRoleRightService = authRoleRightService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthRightToAuthRoleAsync(
        HttpContext httpContext,
        AuthRoleId authRoleId,
        AuthRightId authRightId)
    {
        return (await _authRoleRightService.AddAuthRightToAuthRoleAsync(
            authRoleId,
            authRightId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveAuthRightFromAuthRoleAsync(
        HttpContext httpContext,
        AuthRoleId authRoleId,
        AuthRightId authRightId)
    {
        return (await _authRoleRightService.RemoveAuthRightFromAuthRoleAsync(
            authRoleId,
            authRightId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightCompositionsByRoleIdAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        // no ETag: the composition spans the direct assignments and the inheritance, so no single concurrency token
        // validates it
        return (await _authRoleRightService.GetAuthRightCompositionsByRoleIdAsync(
            authRoleId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenRoleRightMappingAsync(HttpContext httpContext)
    {
        return (await _authRoleRightService.GetMaxConcurrencyTokenRoleRightMappingAsync(httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenRoleRightsAsync(HttpContext httpContext)
    {
        return (await _authRoleRightService.GetMaxConcurrencyTokenRoleRightsAsync(httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightMappingsByRoleNameAsync(HttpContext httpContext, string authRoleName)
    {
        return await httpContext.HandleEtagAsync(
            async () =>
                (await _authRoleRightService.GetMaxConcurrencyTokenRoleRightMappingAsync(httpContext.RequestAborted))
                .Match(static r => r, static _ => 0),
            async () => (await _authRoleRightService.GetAuthRightMappingsByRoleNameAsync(
                authRoleName,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightMappingsByRoleNamesAsync(HttpContext httpContext, string[] authRoleNames)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleRightService.GetMaxConcurrencyTokenRoleRightMappingAsync(
                httpContext.RequestAborted),
            async () => (await _authRoleRightService.GetAuthRightMappingsByRoleNamesAsync(
                authRoleNames,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightsByRoleIdAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleRightService.GetMaxConcurrencyTokenRoleRightsAsync(httpContext.RequestAborted),
            async () => (await _authRoleRightService.GetAuthRightsByRoleIdAsync(authRoleId, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }
}