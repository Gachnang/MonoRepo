using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthPersonalAccessTokens;

/// <summary>Implements a repository for managing personal access tokens in the authentication and authorization system.</summary>
internal sealed class AuthPersonalAccessTokenRepository :
    Repository<AuthDbContext, AuthPersonalAccessToken, AuthPersonalAccessTokenId>, IAuthPersonalAccessTokenRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthPersonalAccessTokenRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthPersonalAccessTokenRepository(
        AuthDbContext dbContext,
        ILogger<AuthPersonalAccessTokenRepository>? logger = null) : base(dbContext, logger)
    {
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthPersonalAccessToken>> GetByUserIdAsync(
        Guid authUserId,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable().Where(token => token.AuthUserId == authUserId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using IDisposable _ = DbContext.DatabaseFilters.SoftDelete.Disable();
        return await GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthPersonalAccessToken> GetDbSet()
    {
        return DbContext.AuthPersonalAccessTokens;
    }
}