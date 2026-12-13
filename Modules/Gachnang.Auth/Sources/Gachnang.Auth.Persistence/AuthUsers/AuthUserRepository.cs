using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthUsers;

internal sealed class AuthUserRepository : HistoryRepository<AuthDbContext, AuthUser, Guid>, IAuthUserRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthUserRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthUserRepository(AuthDbContext dbContext, ILogger<AuthUserRepository>? logger = null) : base(
        dbContext,
        logger) { }

    /// <inheritdoc />
    public async Task<PagedResult<AuthUser>> GetPagedListAsync(
        AuthUserRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(true)
            .WhereIf(
                !string.IsNullOrEmpty(request?.UserName),
                user => user.NormalizedUserName != null && user.NormalizedUserName.Contains(request!.UserName!))
            .WhereIf(
                !string.IsNullOrEmpty(request?.Email),
                user => user.NormalizedEmail != null && user.NormalizedEmail.Contains(request!.Email!))
            .WhereIf(
                !string.IsNullOrEmpty(request?.PhoneNumber),
                user => user.PhoneNumber != null && user.PhoneNumber.Contains(request!.PhoneNumber!))
            .WhereIf(
                request?.TenantId.HasValue ?? false,
                user => user.UserTenants.Any(userTenant => userTenant.TenantId == request!.TenantId!.Value))
            .GetPagedResultDescendingAsync(static t => t.ConcurrencyToken, request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using (DbContext.DatabaseFilters.SoftDelete.Disable())
        {
            return await GetQueryable(true).GetMaxConcurrencyTokenAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<AuthUser?> GetByUserNameAsync(
        string normalizedUserName,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(user => user.NormalizedUserName == normalizedUserName, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUser?> GetByUserNameWithLocalChangesAsync(
        string normalizedUserName,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            user => user.NormalizedUserName == normalizedUserName,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUser?> GetByEmailAsync(
        string normalizedEmail,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthUser?> GetByEmailWithLocalChangesAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return await GetFirstOrDefaultWithLocalChangesAsync(
            user => user.NormalizedEmail == normalizedEmail,
            cancellationToken);
    }

    /// <inheritdoc />
    protected override IQueryable<AuthUser> ApplyNavigationProperties(
        IQueryable<AuthUser> queryable,
        bool asNoTracking = false)
    {
        return queryable.Include(user => user.UserTenants);
    }

    /// <inheritdoc />
    protected override DbSet<AuthUser> GetDbSet()
    {
        return DbContext.AuthUsers;
    }
}
