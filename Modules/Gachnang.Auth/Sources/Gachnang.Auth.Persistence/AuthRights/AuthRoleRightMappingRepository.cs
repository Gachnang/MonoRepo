using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthRights;

internal sealed class AuthRoleRightMappingRepository :
    Repository<AuthDbContext, AuthRoleRightMapping, AuthRoleRightMappingId>,
    IAuthRoleRightMappingRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthRoleRightMappingRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthRoleRightMappingRepository(
        AuthDbContext dbContext,
        ILogger<AuthRoleRightMappingRepository>? logger = null) : base(dbContext, logger) { }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRightMapping>> GetByRoleIdAsync(
        Guid authRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(roleRightMapping => roleRightMapping.AuthRoleId == authRoleId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRightMapping>> GetByRoleIdWithLocalChangesAsync(
        Guid authRoleId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithLocalChangesAsync(
            roleRightMapping => roleRightMapping.AuthRoleId == authRoleId,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRoleRightMapping>> GetByRightIdAsync(
        AuthRightId authRightId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(roleRightMapping => roleRightMapping.AuthRightId == authRightId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRight>> GetRightsByRoleIdAsync(
        Guid authRoleId,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable()
            .Where(roleRightMapping => roleRightMapping.AuthRoleId == authRoleId)
            .Join(
                DbContext.AuthRights,
                roleRightMapping => roleRightMapping.AuthRightId,
                authRight => authRight.Id,
                (_, authRight) => authRight)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRight>> GetRightsByRoleIdsAsync(
        IReadOnlyList<Guid> authRoleIds,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable()
            .Where(roleRightMapping => authRoleIds.Contains(roleRightMapping.AuthRoleId))
            .Join(
                DbContext.AuthRights,
                roleRightMapping => roleRightMapping.AuthRightId,
                authRight => authRight.Id,
                (_, authRight) => authRight)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRight>> GetRightsByRoleNameAsync(
        string normalizedRoleName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<AuthRole> authRoles = asNoTracking ? DbContext.AuthRoles.AsNoTracking() : DbContext.AuthRoles;
        IQueryable<AuthRight> authRights = asNoTracking ? DbContext.AuthRights.AsNoTracking() : DbContext.AuthRights;

        return await GetQueryable(asNoTracking)
            .Join(
                authRoles.Where(role => role.NormalizedName == normalizedRoleName),
                roleRightMapping => roleRightMapping.AuthRoleId,
                authRole => authRole.Id,
                (roleRightMapping, _) => roleRightMapping)
            .Join(
                authRights,
                roleRightMapping => roleRightMapping.AuthRightId,
                authRight => authRight.Id,
                (_, authRight) => authRight)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetRightsByRightIdAsync(
        AuthRightId authRightId,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable()
            .Where(roleRightMapping => roleRightMapping.AuthRightId == authRightId)
            .Join(
                DbContext.AuthRoles,
                roleRightMapping => roleRightMapping.AuthRoleId,
                authRole => authRole.Id,
                (_, role) => role)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        return GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthRoleRightMapping> GetDbSet()
    {
        return DbContext.AuthRoleRightMappings;
    }
}
