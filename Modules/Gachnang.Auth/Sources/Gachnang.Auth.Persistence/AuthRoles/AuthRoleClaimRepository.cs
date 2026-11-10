using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleClaimRepository : Repository<AuthDbContext, AuthRoleClaim, int>, IAuthRoleClaimRepository
{
    public AuthRoleClaimRepository(AuthDbContext dbContext, ILogger<AuthRoleClaimRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<int>>> GetHistoriesByIdAsync(
        int id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthRoleClaim, int>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<int>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthRoleClaim, int>(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable().Where(claim => claim.RoleId == roleId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdWithLocalChangesAsync(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(claim => claim.RoleId == roleId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdAndClaimTypeAsync(
        Guid roleId,
        string claimType,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(claim => claim.RoleId == roleId && claim.ClaimType == claimType)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdAndClaimTypeWithLocalChangesAsync(
        Guid roleId,
        string claimType,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(
            claim => claim.RoleId == roleId && claim.ClaimType == claimType,
            cancellationToken);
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
    protected override DbSet<AuthRoleClaim> GetDbSet()
    {
        return DbContext.AuthRoleClaims;
    }
}