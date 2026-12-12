namespace Gachnang.Auth;

/// <summary>
///     The routes of the <c>Auth</c>-Module that no Refit interface owns: the OpenIddict endpoints and the account
///     forms of the client. Every other route of the module lives in the Refit interface that declares it.
/// </summary>
public static class AuthRoutesPublic
{
    /// <summary>Defines the routes for <see cref="Connect" /> used by openid.</summary>
    public static class Connect
    {
        /// <summary>The group related to connect.</summary>
        public const string Group = "connect";

        /// <summary>
        ///     The sub path for the authorization endpoint. This endpoint is used to interact with the resource owner and
        ///     obtain an authorization grant.
        /// </summary>
        public const string Authorization = $"{Group}/authorize";

        /// <summary>
        ///     The sub path for the end session endpoint. This endpoint is used to log out the user and terminate their
        ///     session.
        /// </summary>
        public const string EndSession = $"{Group}/logout";

        /// <summary>
        ///     The sub path for the introspection endpoint. This endpoint is used to validate and retrieve metadata about an
        ///     access token.
        /// </summary>
        public const string Introspection = $"{Group}/introspect";

        /// <summary>
        ///     The sub path for the token endpoint. This endpoint is used to exchange an authorization grant for an access
        ///     token, refresh token, or ID token.
        /// </summary>
        public const string Token = $"{Group}/token";

        /// <summary>
        ///     The sub path for the user info endpoint. This endpoint is used to retrieve claims about the authenticated
        ///     user.
        /// </summary>
        public const string UserInfo = $"{Group}/userinfo";

        /// <summary>
        ///     The sub path for the end-user verification endpoint. This endpoint is used to verify the identity of the end
        ///     user.
        /// </summary>
        public const string EndUserVerification = $"{Group}/verify";

        /// <summary>
        ///     The sub path for the token revocation endpoint. This endpoint is used to revoke an access token or refresh
        ///     token.
        /// </summary>
        public const string Revocation = $"{Group}/revoke";
    }

    /// <summary>Defines the routes for <see cref="Account" /> used for user account management.</summary>
    public static class Account
    {
        /// <summary>The group related to account.</summary>
        public const string Group = "account";

        /// <summary>The sub path for the consent-form.</summary>
        public const string Consent = $"{Group}/consent";

        /// <summary>The sub path for the tenant-chooser-form.</summary>
        public const string Tenant = $"{Group}/tenant";
    }
}
