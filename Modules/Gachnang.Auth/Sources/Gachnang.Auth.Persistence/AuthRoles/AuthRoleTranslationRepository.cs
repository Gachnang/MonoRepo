using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleTranslationRepository :
    HistoryRepository<AuthDbContext, AuthRoleTranslation, AuthRoleTranslationId>,
    IAuthRoleTranslationRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthRoleTranslationRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthRoleTranslationRepository(AuthDbContext dbContext, ILogger<AuthRoleTranslationRepository>? logger = null)
        : base(dbContext, logger) { }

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
