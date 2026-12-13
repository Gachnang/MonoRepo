using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Provides functionality to manage tenants.</summary>
public interface IAuthTenantManager
{
    /// <summary>Gets a tenant by its identifier.</summary>
    /// <param name="tenantId">The identifier of the tenant.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthTenant?> GetTenantByIdAsync(
        TenantId tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets tenants by its identifiers.</summary>
    /// <param name="tenantIds">The identifiers of the tenants.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthTenant>> GetTenantByIdsAsync(
        IReadOnlyList<TenantId> tenantIds,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a tenant by its identifier.</summary>
    /// <param name="tenantName">The name of the tenant.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthTenant?> GetTenantByNameAsync(
        string tenantName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a tenant from the store.</summary>
    /// <param name="authTenant">The tenant to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthTenant?> DeleteTenantAsync(AuthTenant authTenant, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing tenant in the store.</summary>
    /// <param name="authTenant">The tenant to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthTenant?> UpdateTenantAsync(AuthTenant authTenant, CancellationToken cancellationToken = default);

    /// <summary>Creates a new tenant in the store.</summary>
    /// <param name="authTenant">The tenant to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthTenant> CreateTenantAsync(AuthTenant authTenant, CancellationToken cancellationToken = default);

    /// <summary>Gets all tenants from the store.</summary>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="sortOrder">A string representing the orderings to apply.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthTenant>> GetAllTenantsAsync(
        OrderString? sortOrder = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a paged list of tenants matching the request.</summary>
    /// <param name="request">The filter and paging request.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<PagedResult<AuthTenant>> GetPagedTenantsAsync(
        AuthTenantRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a tenant with the given (not normalized) name exists, optionally excluding one id.</summary>
    /// <param name="tenantName">The not normalized name of the tenant.</param>
    /// <param name="excludedTenantId">An optional identifier to exclude from the existence check.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<bool> ExistsTenantWithNameAsync(
        string tenantName,
        TenantId? excludedTenantId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the user-tenant association for the specified user and tenant identifiers.</summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <param name="tenantId">The unique identifier of the tenant.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<AuthUserTenant?> GetUserTenantByUserIdAndTenantIdAsync(
        UserId userId,
        TenantId tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the user-tenant association for the specified user identifiers.</summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenant>> GetUserTenantByUserIdAsync(
        UserId userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
