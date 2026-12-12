using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthTenants;

internal static class AuthTenantsEntityConfiguration
{
    public static void ConfigureTenants(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureTenant(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureTenant(ModelBuilder modelBuilder, IDbContextMetadata dbContextMetadata, string schema)
    {
        modelBuilder.Entity<AuthTenant>(builder =>
        {
            // table name kept as-is (was nameof(<namespace Tenants>) before the type got renamed to AuthTenant)
            builder.ToTable("Tenants", schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(tenant => tenant.TenantName)
                .HasColumnName(nameof(AuthTenant.TenantName))
                .IsRequired()
                .HasMaxLength(TenantConsts.MaxTenantNameLength);
            builder
                .Property(tenant => tenant.NormalizedTenantName)
                .HasColumnName(nameof(AuthTenant.NormalizedTenantName))
                .IsRequired()
                .HasMaxLength(TenantConsts.MaxTenantNameLength);

            builder.HasIndex(u => u.NormalizedTenantName).HasDatabaseName("IX_Tenants_TenantNameIndex").IsUnique();

            builder.HasMany<AuthUserTenant>().WithOne().HasForeignKey(ur => ur.TenantId).IsRequired();
        });
    }
}
