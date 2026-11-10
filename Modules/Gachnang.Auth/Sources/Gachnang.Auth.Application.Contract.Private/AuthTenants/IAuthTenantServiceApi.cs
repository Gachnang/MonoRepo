using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Refit;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Refit contract of the tenant service endpoints.</summary>
[WithTags(nameof(AuthTenants))]
public interface IAuthTenantServiceApi
{
    /// <summary>Gets the tenant the authenticated user belongs to.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}/{AuthRoutesPublic.Tenants.Current}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthTenantDto>]
    Task<AuthTenantDto> GetCurrentTenantAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of tenants.</summary>
    /// <param name="request">The request to filter and page the tenants.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<PagedResult<AuthTenantDto>>]
    Task<PagedResult<AuthTenantDto>> GetTenantsAsync(
        AuthTenantRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new tenant.</summary>
    /// <param name="dto">The data of the tenant to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthTenantDto>(201)]
    Task<AuthTenantDto> CreateTenantAsync(
        [Body(BodySerializationMethod.Serialized)] AuthTenantCreateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing tenant.</summary>
    /// <param name="tenantId">The unique identifier of the tenant to update.</param>
    /// <param name="dto">The data of the tenant to apply.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}/{AuthRoutesPrivate.Tenants.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthTenantDto>]
    Task<AuthTenantDto> UpdateTenantAsync(
        TenantId tenantId,
        [Body(BodySerializationMethod.Serialized)] AuthTenantUpdateDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes an existing tenant by its unique identifier.</summary>
    /// <param name="tenantId">The unique identifier of the tenant to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}/{AuthRoutesPrivate.Tenants.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthTenantDto>]
    Task<AuthTenantDto> DeleteTenantAsync(TenantId tenantId, CancellationToken cancellationToken = default);

    /// <summary>Gets a single tenant by its unique identifier.</summary>
    /// <param name="tenantId">The unique identifier of the tenant to read.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}/{AuthRoutesPrivate.Tenants.ById}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<AuthTenantDto>]
    Task<AuthTenantDto> GetTenantByIdAsync(TenantId tenantId, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a tenant with the given name exists.</summary>
    /// <param name="tenantName">The name of the tenant to look up.</param>
    /// <param name="excludedTenantId">
    ///     The id of a tenant ignored by the check, typically the tenant being updated.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     <see langword="true" /> if a tenant with the given name exists; otherwise <see langword="false" />.
    /// </returns>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Tenants.Group}/{AuthRoutesPrivate.Tenants.ExistsWithName}")]
    [MapApiAudience(ApiAudience.Private)]
    [MapApiVersion]
    [ProducesResponse<bool>]
    Task<bool> ExistsTenantWithNameAsync(
        string tenantName,
        TenantId? excludedTenantId = null,
        CancellationToken cancellationToken = default);
}