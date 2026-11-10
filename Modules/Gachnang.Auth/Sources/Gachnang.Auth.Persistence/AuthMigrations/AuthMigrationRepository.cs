using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>Defines a repository for managing authentication migrations.</summary>
internal sealed class AuthMigrationRepository : Repository<AuthDbContext, AuthMigration, AuthMigrationId>,
    IAuthMigrationRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuthMigrationRepository" /> class.</summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="logger">The logger.</param>
    public AuthMigrationRepository(AuthDbContext dbContext, ILogger<AuthMigrationRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using (DbContext.DatabaseFilters.SoftDelete.Disable())
        {
            return await GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    protected override DbSet<AuthMigration> GetDbSet()
    {
        return DbContext.AuthMigrations;
    }
}