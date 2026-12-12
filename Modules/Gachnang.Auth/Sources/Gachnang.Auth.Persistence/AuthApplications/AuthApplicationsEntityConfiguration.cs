using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthApplications;

internal static class AuthApplicationsEntityConfiguration
{
    public static void ConfigureAuthApplications(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthApplication(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthApplication(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthApplication>(builder =>
        {
            builder.ToTable(nameof(AuthApplications), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            // other parts of the entity configuration should be done by OpenIddict, add here only custom ones
        });
    }
}
