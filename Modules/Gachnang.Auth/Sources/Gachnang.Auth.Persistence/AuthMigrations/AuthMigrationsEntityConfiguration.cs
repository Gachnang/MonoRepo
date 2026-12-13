using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthMigrations;

internal static class AuthMigrationsEntityConfiguration
{
    public static void ConfigureAuthMigrations(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthMigration(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthMigration(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthMigration>(builder =>
        {
            builder.ToTable(nameof(AuthMigrations), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(m => m.MigrationName)
                .HasColumnName(nameof(AuthMigration.MigrationName))
                .IsRequired()
                .HasMaxLength(AuthMigrationConsts.MaxMigrationNameLength);

            builder.HasIndex(m => m.MigrationName, "IX_AuthMigrations_NameIndex").IsUnique();
        });
    }
}
