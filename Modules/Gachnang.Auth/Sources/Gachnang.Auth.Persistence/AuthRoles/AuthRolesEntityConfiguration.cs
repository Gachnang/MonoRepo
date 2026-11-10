using Microsoft.EntityFrameworkCore;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;

namespace Gachnang.Auth.AuthRoles;

internal static class AuthRolesEntityConfiguration
{
    public static void ConfigureAuthRoles(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthRoleClaim(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthRole(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthRoleTranslation(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthUserRole(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthUserTenantRole(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthRoleClaim(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRoleClaim>(builder =>
        {
            builder.ToTable(nameof(AuthRoleClaim) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(roleClaim => roleClaim.ClaimType)
                .HasColumnName(nameof(AuthRoleClaim.ClaimType))
                .IsRequired()
                .HasMaxLength(AuthRoleClaimConsts.MaxClaimTypeLength);

            builder
                .Property(roleClaim => roleClaim.ClaimValue)
                .HasColumnName(nameof(AuthRoleClaim.ClaimValue))
                .IsRequired()
                .HasMaxLength(AuthRoleClaimConsts.MaxClaimValueLength);

            builder.HasOne<AuthRole>().WithMany().HasForeignKey(ur => ur.RoleId).IsRequired();
        });
    }

    private static void ConfigureAuthRole(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRole>(builder =>
        {
            builder.ToTable(nameof(AuthRoles), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(r => r.Name)
                .HasColumnName(nameof(AuthRole.Name))
                // Nullability doesn't match implicitly implemented member : We're forcing that the name is not null regardless of the base class (MS)
                .IsRequired()
                .HasMaxLength(AuthRoleConsts.MaxRoleNameLength);

            builder
                .Property(r => r.NormalizedName)
                .HasColumnName(nameof(AuthRole.NormalizedName))
                .IsRequired()
                .HasMaxLength(AuthRoleConsts.MaxRoleNameLength);

            builder
                .Property(r => r.ConcurrencyStamp)
                .HasColumnName(nameof(AuthRole.ConcurrencyStamp))
                .IsConcurrencyToken()
                .HasMaxLength(AuthConsts.MaxKeyLength);

            // a deleted role keeps its row for auditing, so uniqueness only spans the living ones
            builder
                .HasIndex(r => r.NormalizedName)
                .HasDatabaseName("IX_AuthRoles_RoleNameIndex")
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            builder.HasMany<AuthUserRole>().WithOne().HasForeignKey(ur => ur.RoleId).IsRequired();
            builder.HasMany<AuthRoleClaim>().WithOne().HasForeignKey(ur => ur.RoleId).IsRequired();
            builder.HasMany<AuthRoleRight>().WithOne().HasForeignKey(ur => ur.AuthRoleId).IsRequired();
            builder.HasMany(r => r.Translations).WithOne().HasForeignKey(ur => ur.AuthRoleId).IsRequired();

            // other parts of the entity configuration should be done by OpenIddict, add here only custom ones
            // but we remove the "ConcurrencyStamp"
            builder.Ignore(r => r.ConcurrencyStamp);
        });
    }

    private static void ConfigureAuthRoleTranslation(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthRoleTranslation>(builder =>
        {
            builder.ToTable(nameof(AuthRoleTranslation) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder.Property(rt => rt.AuthRoleId).HasColumnName(nameof(AuthRoleTranslation.AuthRoleId)).IsRequired();

            builder
                .Property(rt => rt.TranslatedName)
                .HasColumnName(nameof(AuthRoleTranslation.TranslatedName))
                .IsRequired()
                .HasMaxLength(AuthRoleConsts.MaxRoleNameLength);

            builder
                .HasIndex(
                    [nameof(AuthRoleTranslation.AuthRoleId), nameof(AuthRoleTranslation.CultureCode)],
                    "IX_AuthRoleTranslations_RoleId_LanguageIndex")
                .IsUnique();

            builder.HasOne<AuthRole>().WithMany(r => r.Translations).HasForeignKey(ur => ur.AuthRoleId).IsRequired();
        });
    }

    private static void ConfigureAuthUserRole(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUserRole>(builder =>
        {
            builder.ToTable(nameof(AuthUserRole) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder.HasOne<AuthUser>().WithMany().HasForeignKey(ur => ur.UserId).IsRequired();
            builder.HasOne<AuthRole>().WithMany().HasForeignKey(ur => ur.RoleId).IsRequired();
        });
    }

    private static void ConfigureAuthUserTenantRole(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUserTenantRole>(builder =>
        {
            builder.ToTable(nameof(AuthUserTenantRole) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .HasOne<AuthUserTenant>()
                .WithMany()
                .HasForeignKey(userTenantRole => userTenantRole.AuthUserTenantId);

            builder.HasOne<AuthRole>().WithMany().HasForeignKey(userTenantRole => userTenantRole.AuthRoleId);

            builder
                .HasIndex(
                    [nameof(AuthUserTenantRole.AuthUserTenantId), nameof(AuthUserTenantRole.AuthRoleId)],
                    "IX_AuthUserTenantRoles_AuthUserTenantId_AuthRoleId")
                .IsUnique();
        });
    }
}
