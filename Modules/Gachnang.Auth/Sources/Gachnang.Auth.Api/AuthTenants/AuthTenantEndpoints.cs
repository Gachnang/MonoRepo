using System.Text.Json;
using Gachnang.Core.Api;
using Gachnang.Core.Extensions;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Http;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Provides API endpoints for managing tenants.</summary>
[EndpointForRefit<IAuthTenantServicePrivate>]
public sealed class AuthTenantEndpoints : IAuthTenantServicePrivateEndpoints
{
    private readonly IAuthTenantServicePrivate _authTenantService;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    /// <summary>Creates the endpoints with the given service and JSON serializer options.</summary>
    public AuthTenantEndpoints(IAuthTenantServicePrivate authTenantService, JsonSerializerOptions jsonSerializerOptions)
    {
        _authTenantService = authTenantService;
        _jsonSerializerOptions = jsonSerializerOptions;
    }

    /// <inheritdoc />
    public async Task<IResult> GetCurrentTenantAsync(HttpContext httpContext)
    {
        return (await _authTenantService.GetCurrentTenantAsync(httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetTenantsAsync(HttpContext httpContext, AuthTenantRequest request)
    {
        return (await _authTenantService.GetTenantsAsync(request, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> CreateTenantAsync(HttpContext httpContext, AuthTenantCreateDto authTenantUpdateDto)
    {
        return (await _authTenantService.CreateTenantAsync(authTenantUpdateDto, httpContext.RequestAborted))
            .ToCreatedResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> UpdateTenantAsync(
        HttpContext httpContext,
        TenantId tenantId,
        AuthTenantUpdateDto authTenantUpdateDto)
    {
        return (await _authTenantService.UpdateTenantAsync(tenantId, authTenantUpdateDto, httpContext.RequestAborted))
            .ToOkResult(_jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> DeleteTenantAsync(HttpContext httpContext, TenantId tenantId)
    {
        return (await _authTenantService.DeleteTenantAsync(tenantId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> GetTenantByIdAsync(HttpContext httpContext, TenantId tenantId)
    {
        return (await _authTenantService.GetTenantByIdAsync(tenantId, httpContext.RequestAborted)).ToOkResult(
            _jsonSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IResult> ExistsTenantWithNameAsync(
        HttpContext httpContext,
        string tenantName,
        TenantId? excludedTenantId)
    {
        return (await _authTenantService.ExistsTenantWithNameAsync(
            tenantName,
            excludedTenantId,
            httpContext.RequestAborted)).ToOkResult(_jsonSerializerOptions);
    }
}
