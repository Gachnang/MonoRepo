using Gachnang.Auth.Contexts;
using Gachnang.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gachnang.Auth.AuthApplications;

internal sealed class AuthApplicationRepository : HistoryRepository<AuthDbContext, AuthApplication, Guid>,
    IAuthApplicationRepository
{
    public AuthApplicationRepository(AuthDbContext dbContext, ILogger<AuthApplicationRepository>? logger = null) : base(
        dbContext,
        logger) { }

    protected override DbSet<AuthApplication> GetDbSet()
    {
        return DbContext.AuthApplications;
    }
}
