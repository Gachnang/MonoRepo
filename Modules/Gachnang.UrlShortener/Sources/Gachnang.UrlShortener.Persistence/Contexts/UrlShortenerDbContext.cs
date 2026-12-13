using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Gachnang.UrlShortener.ShortUrls;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.UrlShortener.Contexts;

/// <summary>The database context for the <see cref="UrlShortener" /> module.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "EF Core discovers and initializes the DbSet property by reflection; the getter is consumed by ShortUrlRepository.GetDbSet (returns DbContext.ShortUrls).")]
internal sealed class UrlShortenerDbContext : GachnangDbContext
{
    /// <summary>The schema used for the database tables in this context.</summary>
    public const string Schema = "UrlShortener";

    /// <summary>Initializes a new instance of the <see cref="UrlShortenerDbContext" /> class.</summary>
    /// <param name="options">The options for this context.</param>
    public UrlShortenerDbContext(DbContextOptions<UrlShortenerDbContext> options) : base(options) { }

    public DbSet<ShortUrl> ShortUrls { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Set default schema for all entities
        modelBuilder.HasDefaultSchema(Schema);

        // Configure entities
        ConfigureShortUrls(modelBuilder, DbContextMetadata);
    }

    /// <summary>Configures the <see cref="ShortUrl" /> entity.</summary>
    private static void ConfigureShortUrls(ModelBuilder modelBuilder, IDbContextMetadata dbContextMetadata)
    {
        modelBuilder.Entity<ShortUrl>(b =>
        {
            b.ToTable("ShortUrls");
            b.ConfigureEntity(modelBuilder, dbContextMetadata);

            b.Property(e => e.Id).ValueGeneratedOnAdd();

            b.Property(e => e.Name).IsRequired().HasMaxLength(ShortUrlConsts.MaxNameLength);
            // does not need to be saved because it is generated, base62 of the id, but speed up select
            // long.MaxValue will equal to "AzL8n0Y58m7", so greater than 11 characters should never happen
            b.Property(e => e.ShortenedUrl).IsRequired().HasMaxLength(12);
            b.Property(e => e.LongUrl).IsRequired().HasMaxLength(ShortUrlConsts.MaxLongUrlLength);

            b.HasIndex(e => e.ShortenedUrl).IsUnique();
        });
    }
}
