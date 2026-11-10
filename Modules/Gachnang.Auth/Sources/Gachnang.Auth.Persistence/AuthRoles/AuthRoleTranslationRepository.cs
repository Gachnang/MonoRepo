using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleTranslationRepository :
    Repository<AuthDbContext, AuthRoleTranslation, AuthRoleTranslationId>, IAuthRoleTranslationRepository
{
    /// <inheritdoc />
    public AuthRoleTranslationRepository(AuthDbContext dbContext, ILogger<AuthRoleTranslationRepository>? logger = null)
        : base(dbContext, logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRoleTranslationId>>> GetHistoriesByIdAsync(
        AuthRoleTranslationId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthRoleTranslation, AuthRoleTranslationId>(
            id,
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRoleTranslationId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthRoleTranslation, AuthRoleTranslationId>(
            request,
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
    public async Task<IReadOnlyList<AuthRoleTranslation>> GetByRoleIdAsync(
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking).Where(x => x.AuthRoleId == roleId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<AuthRoleTranslation?> GetByRoleIdAndTranslationIdAsync(
        Guid roleId,
        AuthRoleTranslationId authRoleTranslationId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return GetQueryable(asNoTracking)
            .Where(x => x.Id == authRoleTranslationId && x.AuthRoleId == roleId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthRoleTranslation> GetDbSet()
    {
        return DbContext.AuthRoleTranslations;
    }
}