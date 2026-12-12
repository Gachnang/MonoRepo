using Gachnang.Auth.Contexts;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthAuthorizations;

internal sealed class AuthAuthorizationRepository : Repository<AuthDbContext, AuthAuthorization, Guid>,
    IAuthAuthorizationRepository
{
    public AuthAuthorizationRepository(AuthDbContext dbContext, ILogger<AuthAuthorizationRepository>? logger = null) :
        base(dbContext, logger) { }

    protected override DbSet<AuthAuthorization> GetDbSet()
    {
        return DbContext.AuthAuthorizations;
    }
}
