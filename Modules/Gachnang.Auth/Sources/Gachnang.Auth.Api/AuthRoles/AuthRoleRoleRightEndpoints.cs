using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Provides API endpoints for managing authentication role-role-rights.
/// </summary>
[EndpointForRefit<IAuthRoleRoleRightServicePrivate>]
public sealed class AuthRoleRoleRightEndpoints : IAuthRoleRoleRightServicePrivateEndpoints
{
    private readonly IAuthRoleRoleRightServicePrivate _authRoleRoleRightService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthRoleRoleRightEndpoints(
        IAuthRoleRoleRightServicePrivate authRoleRoleRightService,
        JsonSerializerOptions jsonSerializerOptions)
    {
        _authRoleRoleRightService = authRoleRoleRightService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> AddAuthRoleRoleRightAsync(
        HttpContext httpContext,
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId)
    {
        return (await _authRoleRoleRightService.AddAuthRoleRoleRightAsync(
            parentAuthRoleId,
            childAuthRoleId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteAuthRoleRoleRightAsync(
        HttpContext httpContext,
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId)
    {
        return (await _authRoleRoleRightService.DeleteAuthRoleRoleRightAsync(
            parentAuthRoleId,
            childAuthRoleId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRoleRoleRightAsync(
        HttpContext httpContext,
        AuthRoleId parentAuthRoleId,
        AuthRoleId childAuthRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleRoleRightService.GetMaxConcurrencyTokenRoleRoleRightsAsync(
                httpContext.RequestAborted),
            async () => (await _authRoleRoleRightService.GetAuthRoleRoleRightAsync(
                parentAuthRoleId,
                childAuthRoleId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRoleRoleRightByParentAsync(HttpContext httpContext, AuthRoleId parentAuthRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleRoleRightService.GetMaxConcurrencyTokenRoleRoleRightsAsync(
                httpContext.RequestAborted),
            async () => (await _authRoleRoleRightService.GetAuthRoleRoleRightByParentAsync(
                parentAuthRoleId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRoleRoleRightByChildAsync(HttpContext httpContext, AuthRoleId childAuthRoleId)
    {
        return await httpContext.HandleEtagAsync(
            async () => await _authRoleRoleRightService.GetMaxConcurrencyTokenRoleRoleRightsAsync(
                httpContext.RequestAborted),
            async () => (await _authRoleRoleRightService.GetAuthRoleRoleRightByChildAsync(
                childAuthRoleId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenRoleRoleRightsAsync(HttpContext httpContext)
    {
        return (await _authRoleRoleRightService.GetMaxConcurrencyTokenRoleRoleRightsAsync(httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }
}