using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;

namespace Gachnang.Auth;

/// <summary>Defines the public routes for <see cref="Auth" />-Module.</summary>
public static class AuthRoutesPublic
{
    /// <summary>The group related to short URLs.</summary>
    public const string Name = nameof(Auth);

    /// <summary>Defines the routes for <see cref=" IAuthRightServicePublic" />.</summary>
    public static class Rights
    {
        /// <summary>The group related to AuthRights.</summary>
        public const string Group = "rights";

        /// <summary>The sub path to get the current user's rights.</summary>
        public const string GetCurrentUsersRights = "current-user-rights";

        /// <summary>The sub path to get the current user's rights.</summary>
        public const string GetMaxConcurrencyTokenCurrentUsersRights = "max-concurrency-token-current-user-rights";
    }

    /// <summary>Defines the routes for <see cref="IAuthRoleServicePublic" />.</summary>
    public static class Roles
    {
        /// <summary>The group related to AuthRoles.</summary>
        public const string Group = "roles";

        /// <summary>The sub path to get the public roles.</summary>
        public const string MaxConcurrencyTokenRoles = "max-concurrency-token-roles";
    }

    /// <summary>Defines the routes for <see cref="AuthUsers.IAuthUserServicePublic" />.</summary>
    public static class Users
    {
        /// <summary>The group related to AuthUsers.</summary>
        public const string Group = "users";

        /// <summary>The sub path to get the current user.</summary>
        public const string Current = "current";

        /// <summary>The sub path to get the roles of the current user.</summary>
        public const string CurrentRoles = "current/roles";

        /// <summary>The sub path to change the password of the current user.</summary>
        public const string CurrentPassword = "current/password";

        /// <summary>The sub path to enable or disable two factor authentication for the current user.</summary>
        public const string CurrentTwoFactor = "current/two-factor";

        /// <summary>The sub path to verify a two factor token of the current user.</summary>
        public const string CurrentTwoFactorVerification = "current/two-factor/verification";
    }

    /// <summary>Defines the routes for <see cref="AuthTenants.IAuthTenantService" />.</summary>
    public static class Tenants
    {
        /// <summary>The group related to AuthTenants.</summary>
        public const string Group = "tenants";

        /// <summary>The sub path to get the current tenant.</summary>
        public const string Current = "current";
    }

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