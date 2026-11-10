using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthUsers;

internal sealed class AuthUserTokenRepository : Repository<AuthDbContext, AuthUserToken, Guid>, IAuthUserTokenRepository
{
    /// <inheritdoc />
    public AuthUserTokenRepository(AuthDbContext dbContext, ILogger<AuthUserTokenRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<AuthUserToken?> GetAsync(
        Guid userId,
        string loginProvider,
        string name,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking)
            .FirstOrDefaultAsync(
                userToken => userToken.UserId == userId &&
                             userToken.LoginProvider == loginProvider &&
                             userToken.Name == name,
                cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthUserToken> GetDbSet()
    {
        return DbContext.AuthUserTokens;
    }
}