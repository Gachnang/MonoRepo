using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthScopes;

internal sealed class AuthScopeRepository : HistoryRepository<AuthDbContext, AuthScope, Guid>, IAuthScopeRepository
{
    public AuthScopeRepository(AuthDbContext dbContext, ILogger<AuthScopeRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    protected override DbSet<AuthScope> GetDbSet()
    {
        return DbContext.AuthScopes;
    }
}