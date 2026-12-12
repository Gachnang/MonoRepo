using Gachnang.Core.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Gachnang.Core.OpenApiTransformers;

internal sealed class OAuthSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    internal const string SecuritySchemeId = "OAuth2";

    private static readonly Dictionary<string, string> Scopes = new(StringComparer.Ordinal)
    {
        {
            GachnangScopes.OpenId,
            "Required to indicate that the application intends to use OIDC to verify the user's identity."
        },
        { GachnangScopes.Profile, "Access to personal data like name or email." },
        { GachnangScopes.Roles, "Required to determine rights." },
        { GachnangScopes.OfflineAccess, "Allows to request resources for an extended time." },
    };

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        IOptions<OpenApiOption> config = context.ApplicationServices.GetRequiredService<IOptions<OpenApiOption>>();

        // Define the OAuth2 security scheme
        OpenApiSecurityScheme oauthScheme = new()
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new()
            {
                AuthorizationCode = new()
                {
                    AuthorizationUrl = new(config.Value.OAuth.AuthorizationUrl),
                    TokenUrl = new(config.Value.OAuth.TokenUrl),
                    Scopes = Scopes,
                },
            },
            In = ParameterLocation.Header,
            Name = "Authorization",
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "OAuth2 Authorization Code Flow with OpenIddict",
        };

        document.Components ??= new();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
        document.Components.SecuritySchemes[SecuritySchemeId] = oauthScheme;

        // Apply the scheme globally
        document.Security ??= new List<OpenApiSecurityRequirement>();
        document.Security.Clear();
        document.Security.Add(
            new()
            {
                {
                    new(SecuritySchemeId) { Reference = new() { Type = ReferenceType.SecurityScheme } },
                    [GachnangScopes.OpenId, GachnangScopes.Profile, GachnangScopes.Roles]
                },
            });

        return Task.CompletedTask;
    }
}
