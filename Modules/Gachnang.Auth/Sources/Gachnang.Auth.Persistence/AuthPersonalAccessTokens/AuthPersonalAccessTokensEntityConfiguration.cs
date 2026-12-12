using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Auth.AuthPersonalAccessTokens;

internal static class AuthPersonalAccessTokensEntityConfiguration
{
    public static void ConfigureAuthPersonalAccessTokens(
        this ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        ConfigureAuthPersonalAccessToken(modelBuilder, dbContextMetadata, schema);
    }

    private static void ConfigureAuthPersonalAccessToken(
        ModelBuilder modelBuilder,
        IDbContextMetadata dbContextMetadata,
        string schema)
    {
        modelBuilder.Entity<AuthPersonalAccessToken>(builder =>
        {
            builder.ToTable(nameof(AuthPersonalAccessTokens), schema);
            builder.ConfigureEntity(modelBuilder, dbContextMetadata);

            builder
                .Property(t => t.TokenName)
                .HasColumnName(nameof(AuthPersonalAccessToken.TokenName))
                .HasMaxLength(AuthPersonalAccessTokenConsts.MaxTokenNameLength)
                .IsRequired();

            builder
                .Property(t => t.Token)
                .HasColumnName(nameof(AuthPersonalAccessToken.Token))
                .HasMaxLength(AuthPersonalAccessTokenConsts.MaxTokenLength)
                .IsRequired();
        });
    }
}
