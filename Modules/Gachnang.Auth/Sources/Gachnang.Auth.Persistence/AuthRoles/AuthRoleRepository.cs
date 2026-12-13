using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthRoleRepository : HistoryRepository<AuthDbContext, AuthRole, Guid>, IAuthRoleRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthRoleRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthRoleRepository(AuthDbContext dbContext, ILogger<AuthRoleRepository>? logger = null) : base(
        dbContext,
        logger) { }

    /// <inheritdoc />
    public async Task<PagedResult<AuthRole>> GetPagedListAsync(
        AuthRolePrivateRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        bool? isPublic = request?.IsPublic;
        return await GetQueryable(true)
            .WhereIf(
                !string.IsNullOrEmpty(request?.Name),
                role => role.NormalizedName != null && role.NormalizedName.Contains(request!.Name!))
            .WhereIf(isPublic.HasValue, role => role.IsPublic == isPublic!.Value)
            .GetPagedResultAsync(static x => x.Name, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using (DbContext.DatabaseFilters.SoftDelete.Disable())
        {
            // include translation
            return await GetDbSet().GetMaxConcurrencyTokenAsync([DbContext.AuthRoleTranslations], cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<AuthRole?> GetByIdWithLocalChangesAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(authRole => authRole.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRole?> GetByRoleNameAsync(
        string normalizedRoleName,
        Guid? excludedRoleId = null,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable()
            .Where(role => role.NormalizedName == normalizedRoleName &&
                (!excludedRoleId.HasValue || role.Id != excludedRoleId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRole?> GetByRoleNameWithLocalChangesAsync(
        string normalizedRoleName,
        Guid? excludedRoleId = null,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            role => role.NormalizedName == normalizedRoleName &&
                (!excludedRoleId.HasValue || role.Id != excludedRoleId),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetByRoleNamesAsync(
        IReadOnlyList<string> normalizedRoleNames,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable()
            .Where(role => normalizedRoleNames.Contains(role.NormalizedName))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthRole> GetDbSet()
    {
        return DbContext.AuthRoles;
    }

    /// <inheritdoc />
    protected override IQueryable<AuthRole> ApplyNavigationProperties(
        IQueryable<AuthRole> queryable,
        bool asNoTracking = false)
    {
        return queryable.Include(role => role.Translations);
    }
}
