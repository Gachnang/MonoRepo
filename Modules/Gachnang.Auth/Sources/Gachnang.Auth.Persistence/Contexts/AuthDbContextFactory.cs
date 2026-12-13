using Gachnang.Core.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.Contexts;

/// <summary>A factory for creating instances of <see cref="AuthDbContext" />.</summary>
internal sealed class AuthDbContextFactory : GachnangDesignTimeDbContextFactory<AuthDbContext>
{
    protected override void ConfigureOptionsBuilder(DbContextOptionsBuilder optionsBuilder)
    {
        ServiceRegistrationAuthPersistence.ContextOption(optionsBuilder, null);
    }

    protected override AuthDbContext CreateDbContext(DbContextOptions<AuthDbContext> options)
    {
        return new(options);
    }
}
