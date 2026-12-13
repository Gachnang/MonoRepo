using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthTokens;

internal static class AuthTokensEntityConfiguration
{
    public static void ConfigureAuthTokens(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthToken(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthToken(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthToken>(builder =>
        {
            builder.ToTable(nameof(AuthTokens), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            // other parts of the entity configuration should be done by OpenIddict, add here only custom ones
        });
    }
}
