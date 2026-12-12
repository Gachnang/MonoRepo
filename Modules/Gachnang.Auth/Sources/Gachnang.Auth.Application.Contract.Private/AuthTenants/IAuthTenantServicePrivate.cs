using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Represents service that manages tenants.</summary>
[WithTags(nameof(AuthTenants))]
public interface IAuthTenantServicePrivate : IAuthTenantService
{
    /// <summary>Updates tenant.</summary>
    /// <param name="tenantId">The unique identifier of the tenant to update.</param>
    /// <param name="authTenantUpdateDto">The data transfer object containing the information of the tenant to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{GroupName}/{{tenantId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthTenantDto>]
    Task<Result<AuthTenantDto, Problem>> UpdateTenantAsync(
        TenantId tenantId,
        [Body(BodySerializationMethod.Serialized)] AuthTenantUpdateDto authTenantUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new tenant.</summary>
    /// <param name="authTenantUpdateDto">The data transfer object containing the information of the tenant to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthTenantDto>(201)]
    Task<Result<AuthTenantDto, Problem>> CreateTenantAsync(
        [Body(BodySerializationMethod.Serialized)] AuthTenantCreateDto authTenantUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes the tenant with the specified identifier <paramref name="tenantId" />.</summary>
    /// <param name="tenantId">The unique identifier of the tenant to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{GroupName}/{{tenantId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthTenantDto>]
    Task<Result<AuthTenantDto, Problem>> DeleteTenantAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the tenant with the specified identifier <paramref name="tenantId" />.</summary>
    /// <param name="tenantId">The unique identifier of the tenant to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/{{tenantId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthTenantDto>]
    Task<Result<AuthTenantDto, Problem>> GetTenantByIdAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of tenant.</summary>
    /// <param name="request">The request to filter and page the tenants.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<AuthTenantDto>>]
    Task<Result<PagedResult<AuthTenantDto>, Problem>> GetTenantsAsync(
        AuthTenantRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Checks if a tenant with the given name exists, optionally excluding a specific tenant by id.</summary>
    /// <param name="tenantName">The name of the tenant to check.</param>
    /// <param name="excludedTenantId">The id of the tenant to exclude from the check (optional).</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>True if a tenant with the given name exists, otherwise false.</returns>
    [Get($"{GroupName}/exists-tenant-with-name")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ExistsTenantWithNameAsync(
        string tenantName,
        TenantId? excludedTenantId = null,
        CancellationToken cancellationToken = default);
}
