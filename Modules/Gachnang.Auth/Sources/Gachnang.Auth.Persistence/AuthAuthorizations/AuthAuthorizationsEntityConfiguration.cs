using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthAuthorizations;

internal static class AuthAuthorizationsEntityConfiguration
{
    public static void ConfigureAuthAuthorizations(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthAuthorization(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthAuthorization(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthAuthorization>(builder =>
        {
            builder.ToTable(nameof(AuthAuthorizations), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            // other parts of the entity configuration should be done by OpenIddict, add here only custom ones
        });
    }
}
