using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

internal sealed class AuthUserRoleRepository : Repository<AuthDbContext, AuthUserRole, Guid>, IAuthUserRoleRepository
{
    /// <inheritdoc />
    public AuthUserRoleRepository(AuthDbContext dbContext, ILogger<AuthUserRoleRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public Task<PagedResult<IHistoryEntry<Guid>>> GetHistoriesByIdAsync(
        Guid id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesByIdAsync<AuthUserRole, Guid>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PagedResult<IHistoryEntry<Guid>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesAsync<AuthUserRole, Guid>(request, cancellationToken);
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
    public async Task<IReadOnlyList<AuthUserRole>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(userRole => userRole.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserRole?> GetByUserIdAndRoleIdWithLocalChangesAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            userRole => userRole.UserId == userId && userRole.RoleId == roleId,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetRolesByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(userRole => userRole.UserId == userId)
            .Join(
                DbContext.AuthRoles,
                authUserRole => authUserRole.RoleId,
                authRole => authRole.Id,
                (_, authRole) => authRole)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetRolesByUserIdWithLocalChangesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // joins do not work with local changes, so we need to do it manually (SplitQuery)
        List<AuthUserRole> userRoles = await GetWithLocalChangesAsync(
            userRole => userRole.UserId == userId,
            cancellationToken);

        return await GetWithLocalChangesAsync(
            DbContext.AuthRoles,
            // keep in mind that we do not add navigation properties of AuthRole here (They currently did not have one)
            DbContext.AuthRoles,
            role => userRoles.Select(userRole => userRole.RoleId).Contains(role.Id),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<(Guid UserId, AuthRole Role)>> GetRolesByUserIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        List<AuthUserRole> userRoles = await GetQueryable(asNoTracking)
            .Where(userRole => userIds.Contains(userRole.UserId))
            .ToListAsync(cancellationToken);

        if (userRoles.Count == 0)
        {
            return [];
        }

        Guid[] roleIds = [.. userRoles.Select(userRole => userRole.RoleId).Distinct()];
        IQueryable<AuthRole> roleQuery = asNoTracking ? DbContext.AuthRoles.AsNoTracking() : DbContext.AuthRoles;
        Dictionary<Guid, AuthRole> rolesById = await roleQuery
            .Where(role => roleIds.Contains(role.Id))
            .ToDictionaryAsync(role => role.Id, cancellationToken);

        // a membership stays alive when its role gets soft-deleted, so not every role id can be resolved
        return userRoles
            .Where(userRole => rolesById.ContainsKey(userRole.RoleId))
            .Select(userRole => (userRole.UserId, Role: rolesById[userRole.RoleId]))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserRole>> GetByRoleIdAsync(
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(userRole => userRole.RoleId == roleId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserRole>> GetByRoleIdWithLocalChangesAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(userRole => userRole.RoleId == roleId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUserRole?> GetByUserIdAndRoleIdAsync(
        Guid userId,
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(userRole => userRole.UserId == userId && userRole.RoleId == roleId, cancellationToken);
    }
}
