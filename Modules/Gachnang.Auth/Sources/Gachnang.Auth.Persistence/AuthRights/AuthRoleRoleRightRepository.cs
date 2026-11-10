using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

internal sealed class AuthRoleRoleRightRepository : Repository<AuthDbContext, AuthRoleRoleRight, AuthRoleRoleRightId>,
    IAuthRoleRoleRightRepository
{
    /// <inheritdoc />
    public AuthRoleRoleRightRepository(AuthDbContext dbContext, ILogger<AuthRoleRoleRightRepository>? logger = null) :
        base(dbContext, logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRoleRoleRightId>>> GetHistoriesByIdAsync(
        AuthRoleRoleRightId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthRoleRoleRight, AuthRoleRoleRightId>(
            id,
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IHistoryEntry<AuthRoleRoleRightId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthRoleRoleRight, AuthRoleRoleRightId>(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRoleRight>> GetByParentRoleIdAsync(
        Guid parentRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(roleRoleRight => roleRoleRight.ParentRoleId == parentRoleId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRoleRight>> GetByParentRoleIdWithLocalChangesAsync(
        Guid parentRoleId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(
            roleRoleRight => roleRoleRight.ParentRoleId == parentRoleId,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRoleRight>> GetByChildRoleIdAsync(
        Guid childRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(roleRoleRight => roleRoleRight.ChildRoleId == childRoleId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuthRoleRoleRight>> GetByChildRoleIdRecursiveWithLocalChangesAsync(
        Guid childRoleId,
        CancellationToken cancellationToken = default)
    {
        return await GetByChildRoleIdInternalAsync(
            childRoleId,
            async (id, _, token) => await GetWithLocalChangesAsync(
                roleRoleRight => roleRoleRight.ChildRoleId == id,
                token),
            false,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRoleRoleRight?> GetByParentRoleIdAndChildRoleIdAsync(
        Guid parentRoleId,
        Guid childRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(
                roleRoleRight => roleRoleRight.ParentRoleId == parentRoleId && roleRoleRight.ChildRoleId == childRoleId,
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

    private static async Task<IReadOnlyList<AuthRoleRoleRight>> GetByChildRoleIdInternalAsync(
        Guid childRoleId,
        Func<Guid, bool, CancellationToken, Task<List<AuthRoleRoleRight>>> getByChildRoleIdFunc,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        // Use a set and dict to avoid duplicates and loop issues
        HashSet<AuthRoleRoleRight> result = new();
        Dictionary<Guid, IReadOnlyList<AuthRoleRoleRight>> toProcess = new()
        {
            [childRoleId] = await getByChildRoleIdFunc(childRoleId, asNoTracking, cancellationToken),
        };
        int toProcessIndex = 0;

        while (toProcess.Count > toProcessIndex)
        {
            (Guid _, IReadOnlyList<AuthRoleRoleRight> currentRelations) = toProcess.ElementAt(toProcessIndex);
            foreach (AuthRoleRoleRight relation in currentRelations)
            {
                if (result.Add(relation) && !toProcess.ContainsKey(relation.ParentRoleId))
                {
                    // Enqueue parent to find its ancestors
                    toProcess.Add(
                        relation.ParentRoleId,
                        await getByChildRoleIdFunc(relation.ParentRoleId, asNoTracking, cancellationToken));
                }
            }

            toProcessIndex++;
        }

        return result.ToList();
    }

    /// <inheritdoc />
    protected override DbSet<AuthRoleRoleRight> GetDbSet()
    {
        return DbContext.AuthRoleRoleRights;
    }
}