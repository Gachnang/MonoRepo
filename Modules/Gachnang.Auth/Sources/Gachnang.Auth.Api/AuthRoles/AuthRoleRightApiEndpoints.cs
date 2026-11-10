using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Gachnang.Auth.AuthRights;
using Gachnang.Core.Api;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Provides API endpoints for managing authentication role rights.
/// </summary>
[EndpointForRefit<IAuthRoleRightServiceApi>]
public sealed class AuthRoleRightApiEndpoints : IAuthRoleRightServiceApiEndpoints
{
    private readonly IAuthRoleRightServicePrivate _authRoleRightService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthRoleRightApiEndpoints(IAuthRoleRightServicePrivate authRoleRightService,
        JsonSerializerOptions jsonSerializerOptions)
    {
        _authRoleRightService = authRoleRightService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthRightToAuthRoleAsync(HttpContext httpContext, AuthRoleId authRoleId,
        AuthRightId authRightId)
    {
        return (await _authRoleRightService.AddAuthRightToAuthRoleAsync(
            authRoleId,
            authRightId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> RemoveAuthRightFromAuthRoleAsync(HttpContext httpContext, AuthRoleId authRoleId,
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
}