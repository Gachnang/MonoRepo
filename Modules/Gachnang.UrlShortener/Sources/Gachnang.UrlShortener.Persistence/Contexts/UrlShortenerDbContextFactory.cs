using Gachnang.Core.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.UrlShortener.Contexts;

/// <summary>A factory for creating instances of <see cref="UrlShortenerDbContext" />.</summary>
internal sealed class UrlShortenerDbContextFactory : GachnangDesignTimeDbContextFactory<UrlShortenerDbContext>
{
    protected override void ConfigureOptionsBuilder(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer();
    }

    protected override UrlShortenerDbContext CreateDbContext(DbContextOptions<UrlShortenerDbContext> options)
    {
        return new(options);
    }
}
