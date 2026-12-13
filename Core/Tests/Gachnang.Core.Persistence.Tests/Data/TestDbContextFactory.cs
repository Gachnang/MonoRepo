using Gachnang.Core.Contexts;

namespace Gachnang.Core.Data;

/// <summary>A factory for creating instances of <see cref="TestDbContext" />.</summary>
// ReSharper disable once UnusedType.Global Reason: Test-DbContextFactory
public sealed class TestDbContextFactory : GachnangDesignTimeDbContextFactory<TestDbContext>
{
    /// <inheritdoc />
    protected override void ConfigureOptionsBuilder(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer();
    }

    /// <inheritdoc />
    protected override TestDbContext CreateDbContext(DbContextOptions<TestDbContext> options)
    {
        return new(options);
    }
}
