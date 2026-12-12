using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthUsers;

internal sealed class AuthUserClaimRepository : HistoryRepository<AuthDbContext, AuthUserClaim, int>,
    IAuthUserClaimRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthUserClaimRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthUserClaimRepository(AuthDbContext dbContext, ILogger<AuthUserClaimRepository>? logger = null) : base(
        dbContext,
        logger) { }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using (DbContext.DatabaseFilters.SoftDelete.Disable())
        {
            return await GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserClaim>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking).Where(claim => claim.UserId == userId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserClaim>> GetByUserIdWithLocalChangesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(claim => claim.UserId == userId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserClaim>> GetByUserIdAndClaimTypeAsync(
        Guid userId,
        string claimType,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .Where(claim => claim.UserId == userId && claim.ClaimType == claimType)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserClaim>> GetByUserIdAndClaimTypeWithLocalChangesAsync(
        Guid userId,
        string claimType,
        CancellationToken cancellationToken)
    {
        return await GetWithLocalChangesAsync(
            claim => claim.UserId == userId && claim.ClaimType == claimType,
            cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthUserClaim> GetDbSet()
    {
        return DbContext.AuthUserClaims;
    }
}
