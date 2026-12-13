using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Defines a manager for handling tenant operations in the authentication system.</summary>
internal sealed class AuthTenantManager : IAuthTenantManager
{
    private readonly ILookupNormalizer _lookupNormalizer;
    private readonly IAuthUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the <see cref="AuthTenantManager" /> class.</summary>
    /// <param name="unitOfWork">The unit of work to use for database operations.</param>
    /// <param name="lookupNormalizer"> The lookup normalizer to use for normalizing tenant names.</param>
    public AuthTenantManager(IAuthUnitOfWork unitOfWork, ILookupNormalizer lookupNormalizer)
    {
        _unitOfWork = unitOfWork;
        _lookupNormalizer = lookupNormalizer;
    }

    /// <inheritdoc />
    public async Task<AuthTenant?> GetTenantByIdAsync(
        TenantId tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthTenants.GetByIdAsync(tenantId, asNoTracking, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthTenant>> GetTenantByIdsAsync(
        IReadOnlyList<TenantId> tenantIds,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthTenants.GetByIdsAsync(tenantIds, asNoTracking, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthTenant?> GetTenantByNameAsync(
        string tenantName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        string normalizedTenantName = _lookupNormalizer.NormalizeName(tenantName);
        return await _unitOfWork.AuthTenants.GetByTenantNameAsync(normalizedTenantName, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthTenant?> DeleteTenantAsync(
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthTenants.RemoveAsync(authTenant, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthTenant?> UpdateTenantAsync(
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        authTenant.NormalizedTenantName = _lookupNormalizer.NormalizeName(authTenant.TenantName);
        return await _unitOfWork.AuthTenants.UpdateAsync(authTenant, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<AuthTenant>> GetPagedTenantsAsync(
        AuthTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthTenants.GetPagedListAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsTenantWithNameAsync(
        string tenantName,
        TenantId? excludedTenantId = null,
        CancellationToken cancellationToken = default)
    {
        string normalizedTenantName = _lookupNormalizer.NormalizeName(tenantName);
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            AuthTenant? tenant = await _unitOfWork.AuthTenants.GetByTenantNameAsync(
                normalizedTenantName,
                cancellationToken);
            return tenant is not null && (excludedTenantId is null || tenant.Id != excludedTenantId.Value);
        }
    }

    /// <inheritdoc />
    public async Task<AuthTenant> CreateTenantAsync(
        AuthTenant authTenant,
        CancellationToken cancellationToken = default)
    {
        authTenant.NormalizedTenantName = _lookupNormalizer.NormalizeName(authTenant.TenantName);
        return await _unitOfWork.AuthTenants.AddAsync(authTenant, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthTenant>> GetAllTenantsAsync(
        OrderString? sortOrder = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthTenants.GetAllAsync(sortOrder, asNoTracking, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserTenant?> GetUserTenantByUserIdAndTenantIdAsync(
        UserId userId,
        TenantId tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserTenants.GetByUserIdAndTenantIdAsync(
            userId.Value,
            tenantId,
            asNoTracking,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetUserTenantByUserIdAsync(
        UserId userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthUserTenants.GetByUserIdAsync(userId.Value, asNoTracking, cancellationToken);
    }
}
