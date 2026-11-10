using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

internal sealed class
    AuthUserTenantRoleRepository : Repository<AuthDbContext, AuthUserTenantRole, AuthUserTenantRoleId>,
    IAuthUserTenantRoleRepository
{
    public AuthUserTenantRoleRepository(AuthDbContext dbContext, ILogger<AuthUserTenantRoleRepository>? logger = null) :
        base(dbContext, logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthUserTenantRoleId>>> GetHistoriesByIdAsync(
        AuthUserTenantRoleId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthUserTenantRole, AuthUserTenantRoleId>(
            id,
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthUserTenantRoleId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthUserTenantRole, AuthUserTenantRoleId>(request, cancellationToken);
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
    public async Task<IReadOnlyList<AuthUserTenantRole>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        // Join with AuthUserTenant to filter by userId
        return await GetQueryable(asNoTracking)
            .Join(DbContext.AuthUserTenants, utr => utr.AuthUserTenantId, ut => ut.Id, (utr, ut) => new { utr, ut })
            .Where(x => x.ut.AuthUserId == userId)
            .Select(x => x.utr)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenantRole>> GetByTenantIdAsync(
        Guid tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        // Join with AuthUserTenant to filter by tenantId
        return await GetQueryable(asNoTracking)
            .Join(DbContext.AuthUserTenants, utr => utr.AuthUserTenantId, ut => ut.Id, (utr, ut) => new { utr, ut })
            .Where(x => x.ut.TenantId.Value == tenantId)
            .Select(x => x.utr)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenantRole>> GetByUserTenantIdAsync(
        AuthUserTenantId userTenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(utr => utr.AuthUserTenantId == userTenantId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenantRole>> GetByUserTenantIdWithLocalChangesAsync(
        AuthUserTenantId userTenantId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(utr => utr.AuthUserTenantId == userTenantId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<AuthUserTenantRole?> GetByUserTenantIdAndRoleIdAsync(
        AuthUserTenantId userTenantId,
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(
                utr => utr.AuthUserTenantId == userTenantId && utr.AuthRoleId == roleId,
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserTenantRole?> GetByUserTenantIdAndRoleIdWithLocalChangesAsync(
        AuthUserTenantId userTenantId,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            utr => utr.AuthUserTenantId == userTenantId && utr.AuthRoleId == roleId,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenantRole>> GetByRoleIdAsync(
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking).Where(utr => utr.AuthRoleId == roleId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserTenantRole>> GetByRoleIdWithLocalChangesAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(utr => utr.AuthRoleId == roleId, cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthUserTenantRole> GetDbSet()
    {
        return DbContext.AuthUserTenantRoles;
    }
}