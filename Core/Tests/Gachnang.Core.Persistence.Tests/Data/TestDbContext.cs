using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gachnang.Core.Data;

/// <summary>Defines a test database context.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "EF Core initializes the context's DbSet properties through reflection and requires public setters.")]
public sealed class TestDbContext : GachnangDbContext
{
    /// <summary>Initializes a new instance of the <see cref="TestDbContext" /> class.</summary>
    /// <param name="options">The options used to configure the test database context.</param>
    public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }

    /// <summary>Gets the test entities.</summary>
    public DbSet<TestEntity> TestEntities { get; set; }

    /// <summary>Gets the test entities owned by a user.</summary>
    public DbSet<TestEntityOwnedByUser> TestEntitiesOwnedByUser { get; set; }

    /// <summary>Gets the test entities owned by a tenant.</summary>
    public DbSet<TestEntityOwnedByTenant> TestEntitiesOwnedByTenant { get; set; }

    /// <summary>Gets the test entities with guid as key.</summary>
    public DbSet<TestEntityGuid> TestEntityGuids { get; set; }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureTestEntity(modelBuilder);
        ConfigureTestEntityOwnedByUser(modelBuilder, DbContextMetadata);
        ConfigureTestEntityOwnedByTenant(modelBuilder, DbContextMetadata);
        ConfigureTestEntityGuid(modelBuilder, DbContextMetadata);
    }

    /// <summary>Configures <see cref="TestEntity" />.</summary>
    private void ConfigureTestEntity(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestEntity>(b =>
        {
            b.ToTable(nameof(TestEntities));
            ConfigureTestEntity(b, modelBuilder, DbContextMetadata);

            b.Property(x => x.Value).IsRequired().HasMaxLength(50);
        });
    }

    /// <summary>Configures <see cref="TestEntityOwnedByUser" />.</summary>
    private static void ConfigureTestEntityOwnedByUser(ModelBuilder modelBuilder, IDbContextMetadata dbContextMetadata)
    {
        modelBuilder.Entity<TestEntityOwnedByUser>(b =>
        {
            b.ToTable(nameof(TestEntitiesOwnedByUser));
            ConfigureTestEntity(b, modelBuilder, dbContextMetadata);

            b.Property(x => x.Value).IsRequired().HasMaxLength(50);
        });
    }

    /// <summary>Configures <see cref="TestEntityOwnedByTenant" />.</summary>
    private static void ConfigureTestEntityOwnedByTenant(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata)
    {
        modelBuilder.Entity<TestEntityOwnedByTenant>(b =>
        {
            b.ToTable(nameof(TestEntitiesOwnedByTenant));
            ConfigureTestEntity(b, modelBuilder, dbContextMetadata);

            b.Property(x => x.Value).IsRequired().HasMaxLength(50);
        });
    }

    /// <summary>Configures <see cref="TestEntity" />.</summary>
    private static void ConfigureTestEntityGuid(ModelBuilder modelBuilder, IDbContextMetadata dbContextMetadata)
    {
        modelBuilder.Entity<TestEntityGuid>(b =>
        {
            b.ToTable(nameof(TestEntityGuid));
            b.ConfigureEntity(modelBuilder, dbContextMetadata);
            b.Property(x => x.Value).IsRequired().HasMaxLength(50);
        });
    }

    private static void ConfigureTestEntity<T>(
        EntityTypeBuilder<T> b,
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata)
        where T : class, ITestEntity
    {
        b.ConfigureEntity(modelBuilder, dbContextMetadata);

        b.Property(x => x.Value).IsRequired().HasMaxLength(50);
    }
}
