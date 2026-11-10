using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;

namespace Gachnang.Auth.AuthRights;

/// <summary>
///     Provides API endpoints for managing authentication rights.
/// </summary>
[EndpointForRefit<IAuthRightServiceApi>]
public sealed class AuthRightApiEndpoints : IAuthRightServiceApiEndpoints
{
    private readonly IAuthRightServicePrivate _authRightService;
    private readonly IAuthRoleRightServicePrivate _authRoleRightService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given services and JSON serializer options.</summary>
    public AuthRightApiEndpoints(IAuthRightServicePrivate authRightService,
        IAuthRoleRightServicePrivate authRoleRightService, JsonSerializerOptions jsonSerializerOptions)
    {
        _authRightService = authRightService;
        _authRoleRightService = authRoleRightService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> GetCurrentUserRightsAsync(HttpContext httpContext)
    {
        return await httpContext.HandleEtagAsync(
            async () =>
                (await _authRightService.GetMaxConcurrencyTokenCurrentUserRightsAsync(httpContext.RequestAborted))
                .Match(static r => r, static _ => 0),
            async () =>
                (await _authRightService.GetCurrentUserRightsAsync(httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenCurrentUserRightsAsync(HttpContext httpContext)
    {
        return (await _authRightService.GetMaxConcurrencyTokenCurrentUserRightsAsync(httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> ExistsAuthRightWithNameAsync(HttpContext httpContext, string rightName,
        AuthRightId? excludedRightId)
    {
        return await httpContext.HandleEtagAsync(
            async () => (await _authRightService.GetMaxConcurrencyTokenRightsAsync(httpContext.RequestAborted)).Match(
                static r => r,
                static _ => 0),
            async () => (await _authRightService.ExistsAuthRightWithNameAsync(
                rightName,
                excludedRightId,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> UpdateAuthRightAsync(HttpContext httpContext, AuthRightId authRightId,
        AuthRightUpdateDto dto)
    {
        return (await _authRightService.UpdateAuthRightAsync(authRightId, dto, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> CreateAuthRightAsync(HttpContext httpContext, AuthRightCreateDto dto)
    {
        return (await _authRightService.CreateAuthRightAsync(dto, httpContext.RequestAborted)).ToCreatedResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteAuthRightAsync(HttpContext httpContext, AuthRightId authRightId)
    {
        return (await _authRightService.DeleteAuthRightAsync(authRightId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightByIdAsync(HttpContext httpContext, AuthRightId authRightId)
    {
        return (await _authRightService.GetAuthRightByIdAsync(authRightId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightHistoryAsync(HttpContext httpContext, AuthRightId authRightId,
        PagedRequest? request)
    {
        return await httpContext.HandleEtagAsync(
            async () => (await _authRightService.GetMaxConcurrencyTokenRightsAsync(httpContext.RequestAborted)).Match(
                static r => r,
                static _ => 0),
            async () => (await _authRightService.GetAuthRightHistoryAsync(
                authRightId,
                request,
                httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightByNameAsync(HttpContext httpContext, string rightName)
    {
        return (await _authRightService.GetAuthRightByNameAsync(rightName, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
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
    public async Task<IResult> GetAuthRightsByRoleIdAsync(HttpContext httpContext, AuthRoleId authRoleId)
    {
        return (await _authRoleRightService.GetAuthRightsByRoleIdAsync(authRoleId, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightsAsync(HttpContext httpContext, AuthRightRequest? request)
    {
        return await httpContext.HandleEtagAsync(
            async () => (await _authRightService.GetMaxConcurrencyTokenRightsAsync(httpContext.RequestAborted)).Match(
                static r => r,
                static _ => 0),
            async () =>
                (await _authRightService.GetAuthRightsAsync(request!, httpContext.RequestAborted)).ToOkResult(
                    _jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetMaxConcurrencyTokenRightsAsync(HttpContext httpContext)
    {
        return (await _authRightService.GetMaxConcurrencyTokenRightsAsync(httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }
}