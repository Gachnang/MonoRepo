using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthScopes;

internal static class AuthScopesEntityConfiguration
{
    public static void ConfigureAuthScopes(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthScope(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthScope(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthScope>(builder =>
        {
            builder.ToTable(nameof(AuthScopes), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            // other parts of the entity configuration should be done by OpenIddict, add here only custom ones
        });
    }
}
