using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthTenants;

internal sealed class AuthTenantRepository : HistoryRepository<AuthDbContext, AuthTenant, TenantId>,
    IAuthTenantRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthTenantRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthTenantRepository(AuthDbContext dbContext, ILogger<AuthTenantRepository>? logger = null) : base(
        dbContext,
        logger) { }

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
