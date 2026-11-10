using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

internal sealed class AuthRightRepository : Repository<AuthDbContext, AuthRight, AuthRightId>, IAuthRightRepository
{
    public AuthRightRepository(AuthDbContext dbContext, ILogger<AuthRightRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRightId>>> GetHistoriesByIdAsync(
        AuthRightId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthRight, AuthRightId>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRightId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthRight, AuthRightId>(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<AuthRight>> GetPagedListAsync(
        AuthRightRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(true)
            .WhereIf(
                !string.IsNullOrEmpty(request?.RightName),
                r => r.NormalizedRightName.Contains(request!.RightName!))
            .GetPagedResultDescendingAsync(static t => t.ConcurrencyToken, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRight?> GetByIdWithLocalChangesAsync(AuthRightId id, CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(authRight => authRight.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRight?> GetByRightNameAsync(
        string normalizedRightName,
        AuthRightId? excludedRightId = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(role => role.NormalizedRightName == normalizedRightName &&
                           (!excludedRightId.HasValue || role.Id != excludedRightId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRight>> GetByRightNamesAsync(
        IReadOnlyList<string> normalizedRightNames,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        return await GetQueryable(asNoTracking)
            .Where(role => normalizedRightNames.Contains(role.NormalizedRightName))
            .ToListAsync(cancellationToken);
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
    protected override DbSet<AuthRight> GetDbSet()
    {
        return DbContext.AuthRights;
    }
}