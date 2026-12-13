namespace Gachnang.Core.Identity;

/// <summary>Defines the claim types used by the application.</summary>
public static class GachnangClaimTypes
{
    /// <summary>The claim type for the user id.</summary>
    public const string UserId = "sub";

    /// <summary>The claim type for the username.</summary>
    public const string UserName = "name";

    /// <summary>The claim type for the preferred username.</summary>
    public const string PreferredUsername = "preferred_username";

    /// <summary>The claim type for the role.</summary>
    public const string Role = "role";

    /// <summary>The claim type for the email.</summary>
    public const string Email = "email";

    /// <summary>The claim type for the email verified.</summary>
    public const string EmailVerified = "email_verified";

    /// <summary>The claim type for the tenant id.</summary>
    public const string TenantId = "tenant_id";

    /// <summary>The claim type for the tenant name.</summary>
    public const string TenantName = "tenant_name";

    /// <summary>The claim type for the impersonator user id.</summary>
    public const string ImpersonatorUserId = "impersonator_user_id";

    /// <summary>The claim type for the impersonator username.</summary>
    public const string ImpersonatorUserName = "impersonator_user_name";

    /// <summary>The claim type for the impersonator tenant id.</summary>
    public const string ImpersonatorTenantId = "impersonator_tenant_id";

    /// <summary>The claim type for the impersonator tenant name.</summary>
    public const string ImpersonatorTenantName = "impersonator_tenant_name";

    /// <summary>The claim type for the security stamp.</summary>
    public const string SecurityStamp = "security_stamp";

    /// <summary>The claim type for the JWT expiration time.</summary>
    public const string ExpirationTime = "exp";

    /// <summary>The claim type for the JWT issued at time.</summary>
    public const string IssuedAt = "iat";

    /// <summary>The claim type for the JWT not before time.</summary>
    public const string NotBefore = "nbf";

    /// <summary>The claim type for the JWT ID.</summary>
    public const string JwtId = "jti";

    /// <summary>All the claim types.</summary>
    public static readonly string[] AllClaims =
    [
        UserId,
        UserName,
        PreferredUsername,
        Role,
        Email,
        EmailVerified,
        TenantId,
        TenantName,
        ImpersonatorUserId,
        ImpersonatorUserName,
        ImpersonatorTenantId,
        ImpersonatorTenantName,
        SecurityStamp,
        ExpirationTime,
        IssuedAt,
        NotBefore,
        JwtId,
    ];
}
