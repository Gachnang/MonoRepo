using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

internal sealed class AuthRoleRightRepository : Repository<AuthDbContext, AuthRoleRight, AuthRoleRightId>,
    IAuthRoleRightRepository
{
    /// <inheritdoc />
    public AuthRoleRightRepository(AuthDbContext dbContext, ILogger<AuthRoleRightRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRoleRightId>>> GetHistoriesByIdAsync(
        AuthRoleRightId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthRoleRight, AuthRoleRightId>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRoleRightId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthRoleRight, AuthRoleRightId>(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRight>> GetByRoleIdAsync(
        Guid authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(roleRight => roleRight.AuthRoleId == authRoleId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRight>> GetByRoleIdWithLocalChangesAsync(
        Guid authRoleId,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(roleRight => roleRight.AuthRoleId == authRoleId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRight>> GetByRoleIdWithLocalChangesAsync(
        List<Guid> authRoleIds,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(
            roleRight => authRoleIds.Contains(roleRight.AuthRoleId),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRight>> GetByRightIdAsync(
        AuthRightId authRightId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(roleRight => roleRight.AuthRightId == authRightId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRoleRight?> GetByRightIdAndRoleIdAsync(
        AuthRightId authRightId,
        AuthRoleId authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(
                roleRight => roleRight.AuthRightId == authRightId && roleRight.AuthRoleId == authRoleId.Value,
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
    protected override DbSet<AuthRoleRight> GetDbSet()
    {
        return DbContext.AuthRoleRights;
    }
}