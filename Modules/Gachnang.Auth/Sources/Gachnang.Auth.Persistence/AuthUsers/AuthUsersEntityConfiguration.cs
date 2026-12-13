using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthUsers;

internal static class AuthUsersEntityConfiguration
{
    public static void ConfigureAuthUsers(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthUserClaim(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthUserLogin(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthUser(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthUserTenant(modelBuilder, dbContextMetadata, schema);
        ConfigureAuthUserToken(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthUserClaim(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUserClaim>(builder =>
        {
            builder.ToTable(nameof(AuthUserClaim) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(uc => uc.ClaimType)
                .HasColumnName(nameof(AuthUserClaim.ClaimType))
                .HasMaxLength(AuthUserClaimConsts.MaxClaimTypeLength);

            builder
                .Property(uc => uc.ClaimValue)
                .HasColumnName(nameof(AuthUserClaim.ClaimValue))
                .HasMaxLength(AuthUserClaimConsts.MaxClaimValueLength);

            builder.HasOne<AuthUser>().WithMany().HasForeignKey(ur => ur.UserId).IsRequired();
        });
    }

    private static void ConfigureAuthUserLogin(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUserLogin>(builder =>
        {
            builder.ToTable(nameof(AuthUserLogin) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(ul => ul.LoginProvider)
                .HasColumnName(nameof(AuthUserLogin.LoginProvider))
                .IsRequired()
                .HasMaxLength(AuthConsts.MaxKeyLength);

            builder
                .Property(ul => ul.ProviderKey)
                .HasColumnName(nameof(AuthUserLogin.ProviderKey))
                .IsRequired()
                .HasMaxLength(AuthConsts.MaxKeyLength);

            builder
                .Property(ul => ul.ProviderDisplayName)
                .HasColumnName(nameof(AuthUserLogin.ProviderDisplayName))
                .HasMaxLength(AuthConsts.MaxKeyLength);

            builder.HasOne<AuthUser>().WithMany().HasForeignKey(ur => ur.UserId).IsRequired();
        });
    }

#pragma warning disable MA0051 // Method is too long, but entity configuration methods should not be split
    private static void ConfigureAuthUser(
#pragma warning restore MA0051
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUser>(builder =>
        {
            builder.ToTable(nameof(AuthUsers), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(u => u.UserName)
                .HasColumnName(nameof(AuthUser.UserName))
                .IsRequired()
                .HasMaxLength(AuthUserConsts.MaxUserNameLength);
            builder
                .Property(u => u.NormalizedUserName)
                .HasColumnName(nameof(AuthUser.NormalizedUserName))
                .IsRequired()
                .HasMaxLength(AuthUserConsts.MaxUserNameLength);

            builder
                .Property(u => u.Email)
                .HasColumnName(nameof(AuthUser.Email))
                .IsRequired()
                .HasMaxLength(AuthUserConsts.MaxEmailLength);
            builder
                .Property(u => u.NormalizedEmail)
                .HasColumnName(nameof(AuthUser.NormalizedEmail))
                .IsRequired()
                .HasMaxLength(AuthUserConsts.MaxEmailLength);
            builder.Property(u => u.EmailConfirmed).HasColumnName(nameof(AuthUser.EmailConfirmed)).IsRequired();

            builder
                .Property(u => u.PhoneNumber)
                .HasColumnName(nameof(AuthUser.PhoneNumber))
                .HasMaxLength(AuthUserConsts.MaxPhoneNumberLength);
            builder
                .Property(u => u.PhoneNumberConfirmed)
                .HasColumnName(nameof(AuthUser.PhoneNumberConfirmed))
                .IsRequired();

            builder.Property(u => u.LockoutEnd).HasColumnName(nameof(AuthUser.LockoutEnd)).IsRequired(false);
            builder.Property(u => u.LockoutEnabled).HasColumnName(nameof(AuthUser.LockoutEnabled)).IsRequired();
            builder.Property(u => u.AccessFailedCount).HasColumnName(nameof(AuthUser.AccessFailedCount)).IsRequired();
            builder.Property(u => u.TwoFactorEnabled).HasColumnName(nameof(AuthUser.TwoFactorEnabled)).IsRequired();

            builder
                .Property(u => u.PreferredUsername)
                .HasColumnName(nameof(AuthUser.PreferredUsername))
                .HasMaxLength(AuthUserConsts.MaxPreferredUserNameLength);

            builder
                .Property(u => u.SecurityStamp)
                .HasColumnName(nameof(AuthUser.SecurityStamp))
                .HasMaxLength(AuthConsts.MaxKeyLength);
            builder
                .Property(u => u.PasswordHash)
                .HasColumnName(nameof(AuthUser.PasswordHash))
                .HasMaxLength(AuthConsts.MaxValueLength);

            // we use our own concurrency token, so we don't need the one from Identity
            builder.Ignore(u => u.ConcurrencyStamp);

            builder.HasIndex(u => u.NormalizedUserName).HasDatabaseName("IX_AuthUsers_UserNameIndex").IsUnique();
            builder.HasIndex(u => u.NormalizedEmail).HasDatabaseName("IX_AuthUsers_EmailIndex").IsUnique();

            builder.HasMany<AuthUserRole>().WithOne().HasForeignKey(ur => ur.UserId).IsRequired();
            builder.HasMany<AuthUserClaim>().WithOne().HasForeignKey(ur => ur.UserId).IsRequired();
            builder.HasMany<AuthUserLogin>().WithOne().HasForeignKey(ur => ur.UserId).IsRequired();
            builder.HasMany<AuthUserToken>().WithOne().HasForeignKey(ur => ur.UserId).IsRequired();

            builder.HasMany(u => u.UserTenants).WithOne().HasForeignKey(ur => ur.AuthUserId).IsRequired();
        });
    }

    private static void ConfigureAuthUserTenant(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUserTenant>(builder =>
        {
            builder.ToTable(nameof(AuthUserTenant) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder.HasOne<AuthUser>().WithMany(u => u.UserTenants).HasForeignKey(userTenant => userTenant.AuthUserId);

            builder.HasOne<AuthTenant>().WithMany().HasForeignKey(userTenant => userTenant.TenantId);

            builder
                .HasIndex(
                    [nameof(AuthUserTenant.AuthUserId), nameof(AuthUserTenant.TenantId)],
                    "IX_AuthUserTenants_AuthUserId_TenantId")
                .IsUnique();
        });
    }

    private static void ConfigureAuthUserToken(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthUserToken>(builder =>
        {
            builder.ToTable(nameof(AuthUserToken) + "s", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(ut => ut.LoginProvider)
                .HasColumnName(nameof(AuthUserToken.LoginProvider))
                .IsRequired()
                .HasMaxLength(AuthConsts.MaxKeyLength);

            builder
                .Property(ut => ut.Name)
                .HasColumnName(nameof(AuthUserToken.Name))
                .IsRequired()
                .HasMaxLength(AuthConsts.MaxKeyLength);

            // the size of the value is unlimited, because the token could be a JWT token containing a lot of data...
            // Depending on configuration, this entity will not be used.
            builder.Property(ut => ut.Value).HasColumnName(nameof(AuthUserToken.Value));

            builder.HasOne<AuthUser>().WithMany().HasForeignKey(ur => ur.UserId).IsRequired();
        });
    }
}
