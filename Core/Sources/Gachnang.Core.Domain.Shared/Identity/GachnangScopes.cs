// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library
// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library Public API

namespace Gachnang.Core.Identity;

/// <summary>Represents the scopes. Based on the scopes, the claims are defined.</summary>
/// <remarks>
///     These scopes are commonly used in authentication and authorization scenarios to specify the level of access or
///     permissions requested by an application.
/// </remarks>
public static class GachnangScopes
{
    /// <summary>Predefined scope by OpenIdConnect for the OfflineAccess. Allows to request resources for an extended time.</summary>
    public const string OfflineAccess = "offline_access";

    /// <summary>
    ///     Predefined scope by OpenIdConnect for the OpenId. Required to indicate that the application intends to use
    ///     OIDC to verify the user's identity.
    /// </summary>
    public const string OpenId = "openid";

    /// <summary>Predefined scope by OpenIddict for the Profile. Allows access to personal data like name or email.</summary>
    public const string Profile = "profile";

    /// <summary>Predefined scope by OpenIddict for the Roles. Required to determine rights.</summary>
    public const string Roles = "roles";

    /// <summary>
    ///     Predefined scope by OpenIdConnect for the UserImpersonation. Allows access to impersonate someone if the
    ///     rights also allow it.
    /// </summary>
    public const string UserImpersonation = "user_impersonation";

    /// <summary>The mapping between the claim and the scope.</summary>
    private static readonly IReadOnlyDictionary<string, string> ClaimToScopeMap
        = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Profile
            { GachnangClaimTypes.UserId, Profile },
            { GachnangClaimTypes.UserName, Profile },
            { GachnangClaimTypes.PreferredUsername, Profile },
            { GachnangClaimTypes.TenantId, Profile },
            { GachnangClaimTypes.TenantName, Profile },
            { GachnangClaimTypes.Email, Profile },
            { GachnangClaimTypes.EmailVerified, Profile },
            // Roles
            { GachnangClaimTypes.Role, Roles },
            // UserImpersonation
            { GachnangClaimTypes.ImpersonatorUserId, UserImpersonation },
            { GachnangClaimTypes.ImpersonatorUserName, UserImpersonation },
            { GachnangClaimTypes.ImpersonatorTenantId, UserImpersonation },
            { GachnangClaimTypes.ImpersonatorTenantName, UserImpersonation },
        };

    /// <summary>Gets a read-only list of all predefined authentication scopes.</summary>
    public static readonly string[] AllScopes =
    [
        OfflineAccess,
        OpenId,
        Profile,
        Roles,
        UserImpersonation,
    ];

    /// <summary>Get the claims by the scope.</summary>
    /// <param name="scope">The scope to get the claims for.</param>
    public static IEnumerable<string> GetClaimsByScope(string scope)
    {
        return ClaimToScopeMap.Where(x => x.Value.Equals(scope, StringComparison.OrdinalIgnoreCase)).Select(x => x.Key);
    }

    /// <summary>Get the scope by the claim.</summary>
    /// <param name="claim">The claim to get the scope for.</param>
    public static string? GetScopeByClaim(string claim)
    {
        return ClaimToScopeMap.GetValueOrDefault(claim);
    }
}
