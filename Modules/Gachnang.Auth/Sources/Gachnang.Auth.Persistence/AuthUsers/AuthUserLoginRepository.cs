using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Implements a repository for managing user logins in the authentication and authorization system.</summary>
internal sealed class AuthUserLoginRepository : Repository<AuthDbContext, AuthUserLogin, Guid>, IAuthUserLoginRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthUserLoginRepository" /> class.</summary>
    /// <param name="dbContext">The database context used for data access.</param>
    /// <param name="logger">The logger instance for logging operations.</param>
    public AuthUserLoginRepository(AuthDbContext dbContext, ILogger<AuthUserLoginRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthUserLogin>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default)
    {
        return await GetQueryable(asNoTracking).Where(login => login.UserId == userId).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override DbSet<AuthUserLogin> GetDbSet()
    {
        return DbContext.AuthUserLogins;
    }
}