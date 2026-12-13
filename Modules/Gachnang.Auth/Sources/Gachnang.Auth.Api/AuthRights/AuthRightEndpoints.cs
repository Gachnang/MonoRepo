using System.Text.Json;
using Gachnang.Core.Api;
using Gachnang.Core.Caches;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Microsoft.AspNetCore.Http;

namespace Gachnang.Auth.AuthRights;

/// <summary>Provides API endpoints for managing authentication rights.</summary>
[EndpointForRefit<IAuthRightServicePrivate>]
public sealed class AuthRightEndpoints : IAuthRightServicePrivateEndpoints
{
    private readonly IAuthRightServicePrivate _authRightService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthRightEndpoints(IAuthRightServicePrivate authRightService, JsonSerializerOptions jsonSerializerOptions)
    {
        _authRightService = authRightService;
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
    public async Task<IResult> ExistsAuthRightWithNameAsync(
        HttpContext httpContext,
        string rightName,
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
    public async Task<IResult> UpdateAuthRightAsync(
        HttpContext httpContext,
        AuthRightId authRightId,
        AuthRightUpdateDto authRightUpdateDto)
    {
        return (await _authRightService.UpdateAuthRightAsync(
            authRightId,
            authRightUpdateDto,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> CreateAuthRightAsync(HttpContext httpContext, AuthRightCreateDto authRightCreateDto)
    {
        return (await _authRightService.CreateAuthRightAsync(authRightCreateDto, httpContext.RequestAborted))
            .ToCreatedResult(_jsonSerializerOptions);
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
        return await httpContext.HandleEtagAsync(
            async () => await _authRightService.GetMaxConcurrencyTokenRightsAsync(httpContext.RequestAborted),
            async () => (await _authRightService.GetAuthRightByIdAsync(authRightId, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
    }

    /// <inheritdoc />
    public async Task<IResult> GetAuthRightHistoryAsync(
        HttpContext httpContext,
        AuthRightId authRightId,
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
        return await httpContext.HandleEtagAsync(
            async () => await _authRightService.GetMaxConcurrencyTokenRightsAsync(httpContext.RequestAborted),
            async () => (await _authRightService.GetAuthRightByNameAsync(rightName, httpContext.RequestAborted))
                .ToOkResult(_jsonSerializerOptions));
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
