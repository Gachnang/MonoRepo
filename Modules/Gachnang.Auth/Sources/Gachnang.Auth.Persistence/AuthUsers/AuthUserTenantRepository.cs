using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Implements a repository for managing user-tenant associations in the authentication and authorization system.</summary>
internal sealed class AuthUserTenantRepository : Repository<AuthDbContext, AuthUserTenant, AuthUserTenantId>,
    IAuthUserTenantRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthUserTenantRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthUserTenantRepository(AuthDbContext dbContext, ILogger<AuthUserTenantRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthUserTenantId>>> GetHistoriesByIdAsync(
        AuthUserTenantId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthUserTenant, AuthUserTenantId>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthUserTenantId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthUserTenant, AuthUserTenantId>(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using (DbContext.DatabaseFilters.SoftDelete.Disable())
        {
            return await GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetByTenantIdAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable().Where(ut => ut.TenantId == tenantId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetByTenantIdWithLocalChangesAsync(
        TenantId tenantId,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(ut => ut.TenantId == tenantId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking).Where(ut => ut.AuthUserId == userId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenant>> GetByUserIdWithLocalChangesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(ut => ut.AuthUserId == userId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserTenant?> GetByUserIdAndTenantIdAsync(
        Guid userId,
        TenantId tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(ut => ut.AuthUserId == userId && ut.TenantId == tenantId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserTenant?> GetByUserIdAndTenantIdWithLocalChangesAsync(
        Guid userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            ut => ut.AuthUserId == userId && ut.TenantId == tenantId,
            cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthUserTenant> GetDbSet()
    {
        return DbContext.AuthUserTenants;
    }
}