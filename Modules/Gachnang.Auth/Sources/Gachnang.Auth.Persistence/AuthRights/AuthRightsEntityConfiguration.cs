using Microsoft.EntityFrameworkCore;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthRights;

internal static class AuthRightsEntityConfiguration
{
    public static void ConfigureAuthRights(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthRight(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthRoleRightMapping(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthRoleRight(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthRoleRoleRight(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthRight(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRight>(builder =>
        {
            builder.ToTable(nameof(AuthRights), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(r => r.RightName)
                .HasColumnName(nameof(AuthRight.RightName))
                .IsRequired()
                .HasMaxLength(AuthRightConsts.MaxRightNameLength);
            builder
                .Property(r => r.NormalizedRightName)
                .HasColumnName(nameof(AuthRight.NormalizedRightName))
                .IsRequired()
                .HasMaxLength(AuthRightConsts.MaxRightNameLength);

            // a deleted right keeps its row for auditing, so uniqueness only spans the living ones
            builder
                .HasIndex(r => r.NormalizedRightName)
                .HasDatabaseName("IX_Rights_RightNameIndex")
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            builder.HasMany<AuthRoleRight>().WithOne().HasForeignKey(ur => ur.AuthRightId).IsRequired();
        });
    }

    private static void ConfigureAuthRoleRightMapping(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRoleRightMapping>(builder =>
        {
            builder.ToTable(nameof(AuthRoleRightMapping) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .HasOne<AuthRole>()
                .WithMany()
                .HasForeignKey(authRoleRightMapping => authRoleRightMapping.AuthRoleId);
            builder
                .HasOne<AuthRight>()
                .WithMany()
                .HasForeignKey(authRoleRightMapping => authRoleRightMapping.AuthRightId);

            builder
                .HasIndex(authRoleRightMapping =>
                    new { authRoleRightMapping.AuthRoleId, RightId = authRoleRightMapping.AuthRightId })
                .IsUnique()
                .HasDatabaseName("IX_AuthRoleRightMapping_AuthRoleId_AuthRightId");
        });
    }

    private static void ConfigureAuthRoleRight(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRoleRight>(builder =>
        {
            builder.ToTable(nameof(AuthRoleRight) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .HasIndex(rr => new { RoleId = rr.AuthRoleId, RightId = rr.AuthRightId })
                .IsUnique()
                .HasDatabaseName("IX_AuthRoleRights_RoleId_RightId");

            builder.HasOne<AuthRole>().WithMany().HasForeignKey(ur => ur.AuthRoleId).IsRequired();
            builder.HasOne<AuthRight>().WithMany().HasForeignKey(ur => ur.AuthRightId).IsRequired();
        });
    }

    private static void ConfigureAuthRoleRoleRight(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRoleRoleRight>(builder =>
        {
            builder.ToTable(nameof(AuthRoleRoleRight) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .HasOne<AuthRole>()
                .WithMany()
                .HasForeignKey(roleRoleRight => roleRoleRight.ParentRoleId)
                .OnDelete(DeleteBehavior.Restrict);
            builder
                .HasOne<AuthRole>()
                .WithMany()
                .HasForeignKey(roleRoleRight => roleRoleRight.ChildRoleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .HasIndex(roleRoleRight => new { roleRoleRight.ParentRoleId, RightId = roleRoleRight.ChildRoleId })
                .IsUnique()
                .HasDatabaseName("IX_AuthRoleRoleRight_ParentRoleId_ChildRoleId");
        });
    }
}
