using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthTokens;

internal sealed class AuthTokenRepository : Repository<AuthDbContext, AuthToken, Guid>, IAuthTokenRepository
{
    public AuthTokenRepository(AuthDbContext dbContext, ILogger<AuthTokenRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    protected override DbSet<AuthToken> GetDbSet()
    {
        return DbContext.AuthTokens;
    }
}