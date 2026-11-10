using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthTenants;

internal sealed class AuthTenantRepository : Repository<AuthDbContext, AuthTenant, TenantId>, IAuthTenantRepository
{
    /// <inheritdoc />
    public AuthTenantRepository(AuthDbContext dbContext, ILogger<AuthTenantRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<AuthTenant>> GetPagedListAsync(
        AuthTenantRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(true)
            .WhereIf(
                !string.IsNullOrEmpty(request?.TenantName),
                x => x.NormalizedTenantName.Contains(request!.TenantName!))
            .GetPagedResultDescendingAsync(static t => t.ConcurrencyToken, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthTenant?> GetByTenantNameAsync(
        string normalizedTenantName,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable()
            .Where(x => x.NormalizedTenantName == normalizedTenantName)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<TenantId>>> GetHistoriesByIdAsync(
        TenantId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthTenant, TenantId>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<TenantId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthTenant, TenantId>(request, cancellationToken);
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
    protected override DbSet<AuthTenant> GetDbSet()
    {
        return DbContext.Tenants;
    }
}