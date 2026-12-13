namespace Gachnang.Core;

/// <summary>Defines options for configuring Swagger UI.</summary>
public sealed class OpenApiOption
{
    /// <summary>Options for configuring OAuthClient.</summary>
    public OpenApiOAuthOptions OAuth { get; set; } = new();

    /// <summary>Options for configuring OpenApiDocument.</summary>
    public OpenApiDocumentOptions Document { get; set; } = new();

    /// <summary>Defines options for configuring OAuthClient.</summary>
    public sealed class OpenApiOAuthOptions
    {
        /// <summary>The URL to the 'authorize' endpoint of the OAuth-Identity-Server.
        ///     <example>https://your-auth-server/connect/authorize</example>
        /// </summary>
        public string AuthorizationUrl { get; set; } = string.Empty;

        /// <summary>The URL to the 'token' endpoint of the OAuth-Identity-Server.
        ///     <example>https://your-auth-server/connect/token</example>
        /// </summary>
        public string TokenUrl { get; set; } = string.Empty;

        /// <summary>
        ///     The client ID for OAuth2 authentication in Swagger UI.
        ///     <see cref="NSwag.AspNetCore.OAuth2ClientSettings.ClientId" />
        /// </summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>
        ///     The client secret for OAuth2 authentication in Swagger UI.
        ///     <see cref="NSwag.AspNetCore.OAuth2ClientSettings.ClientSecret" />
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>
        ///     The client app name for OAuth2 authentication in Swagger UI.
        ///     <see cref="NSwag.AspNetCore.OAuth2ClientSettings.AppName" />
        /// </summary>
        public string AppName { get; set; } = "Swagger UI";

        /// <summary>
        ///     Proof Key for Code Exchange. Only applies to `accessCode` flow.
        ///     <see cref="NSwag.AspNetCore.OAuth2ClientSettings.UsePkceWithAuthorizationCodeGrant" />
        /// </summary>
        public bool UsePkceWithAuthorizationCodeGrant { get; set; } = true;
    }

    /// <summary>Defines options for configuring OpenApiDocument.</summary>
    public sealed class OpenApiDocumentOptions
    {
        /// <summary>The title written into every OpenAPI document's info; unset or empty keeps the framework default.</summary>
        public string? Title { get; set; }

        /// <summary>The description written into every OpenAPI document's info; unset or empty keeps the framework default.</summary>
        public string? Description { get; set; }
    }
}
