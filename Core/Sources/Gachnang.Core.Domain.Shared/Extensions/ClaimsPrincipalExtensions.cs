using System.Globalization;
using System.Security.Claims;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Extensions;

/// <summary>Contains extension methods for <see cref="ClaimsPrincipal" />.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>Gets a value indicating whether the user is authenticated.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the value from. </param>
    public static bool GetIsAuthenticated(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal.GetUserId().HasValue;
    }

    /// <summary>Gets the users id.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users id from. </param>
    public static UserId? GetUserId(this ClaimsPrincipal? claimsPrincipal)
    {
        string? userIdString = claimsPrincipal?.FindFirst(GachnangClaimTypes.UserId)?.Value;
        return userIdString != null && Guid.TryParse(userIdString, out Guid userIdGuid) ? new UserId(userIdGuid) : null;
    }

    /// <summary>Gets the users username.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users username from. </param>
    public static string? GetUserName(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.UserName)?.Value;
    }

    /// <summary>Gets the users preferred username.
    ///     <para>Falls back to the users username if the preferred username is not set.</para>
    /// </summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users preferred username from.</param>
    public static string? GetPreferredUsername(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.PreferredUsername)?.Value ?? claimsPrincipal.GetUserName();
    }

    /// <summary>Gets the users email.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users email from. </param>
    public static string? GetEmail(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.Email)?.Value;
    }

    /// <summary>Gets a value indicating whether the Email is verified.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the value from. </param>
    public static bool GetEmailVerified(this ClaimsPrincipal? claimsPrincipal)
    {
        string? emailVerifiedString = claimsPrincipal?.FindFirst(GachnangClaimTypes.EmailVerified)?.Value;
        return emailVerifiedString != null &&
            bool.TryParse(emailVerifiedString, out bool emailVerified) &&
            emailVerified;
    }

    /// <summary>Gets the users tenant id.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users tenant id from. </param>
    public static TenantId? GetTenantId(this ClaimsPrincipal? claimsPrincipal)
    {
        string? tenantIdString = claimsPrincipal?.FindFirst(GachnangClaimTypes.TenantId)?.Value;
        return tenantIdString != null && Guid.TryParse(tenantIdString, out Guid tenantIdGuid)
            ? new TenantId(tenantIdGuid)
            : null;
    }

    /// <summary>Gets the users tenant name.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users tenant name from. </param>
    public static string? GetTenantName(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.TenantName)?.Value;
    }

    /// <summary>Gets a value indicating whether the current user is an impersonator.
    ///     <para>An impersonator is a user who is acting on behalf of another user.</para>
    /// </summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the value from. </param>
    public static bool GetIsImpersonator(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.GetImpersonatorUserId().HasValue ?? false;
    }

    /// <summary>Gets the users real id.
    ///     <para>The <see cref="UserId" /> will be the one of the user being impersonated.</para>
    ///     <para>RFC 8693, OAuth 2.0 Token Exchange <see href="https://www.rfc-editor.org/rfc/rfc8693" /></para>
    /// </summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users real id from. </param>
    public static UserId? GetImpersonatorUserId(this ClaimsPrincipal? claimsPrincipal)
    {
        string? impersonatorUserIdString = claimsPrincipal?.FindFirst(GachnangClaimTypes.ImpersonatorUserId)?.Value;
        return impersonatorUserIdString != null &&
            Guid.TryParse(impersonatorUserIdString, out Guid impersonatorUserIdGuid)
                ? new UserId(impersonatorUserIdGuid)
                : null;
    }

    /// <summary>Gets the users real name.
    ///     <para>The user name will be the one of the user being impersonated.</para>
    /// </summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users real id from. </param>
    public static string? GetImpersonatorUserName(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.ImpersonatorUserName)?.Value;
    }

    /// <summary>Gets the users real tenant id.
    ///     <para>The <see cref="TenantId" /> will be the one of the user being impersonated.</para>
    /// </summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users real tenant id from. </param>
    public static TenantId? GetImpersonatorTenantId(this ClaimsPrincipal? claimsPrincipal)
    {
        string? impersonatorTenantIdString = claimsPrincipal?.FindFirst(GachnangClaimTypes.ImpersonatorTenantId)?.Value;
        return impersonatorTenantIdString != null &&
            Guid.TryParse(impersonatorTenantIdString, out Guid impersonatorTenantIdGuid)
                ? new TenantId(impersonatorTenantIdGuid)
                : null;
    }

    /// <summary>Gets the users real tenant name.
    ///     <para>The tenant name will be the one of the user being impersonated.</para>
    /// </summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the users real id from. </param>
    public static string? GetImpersonatorTenantName(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.ImpersonatorTenantName)?.Value;
    }

    /// <summary>Gets the users roles.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the roles from. </param>
    public static string[] GetRoles(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal
                ?.FindAll(GachnangClaimTypes.Role)
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray() ??
            [];
    }

    /// <summary>Gets the JWT expiration time.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the expiration time from. </param>
    /// <returns>The expiration time as a <see cref="DateTimeOffset" />, or <see langword="null" /> if not present.</returns>
    public static DateTimeOffset? GetExpirationTime(this ClaimsPrincipal? claimsPrincipal)
    {
        return GetNumericDateClaim(claimsPrincipal, GachnangClaimTypes.ExpirationTime);
    }

    /// <summary>Gets the JWT issued at time.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the issued at time from. </param>
    /// <returns>The issued at time as a <see cref="DateTimeOffset" />, or <see langword="null" /> if not present.</returns>
    public static DateTimeOffset? GetIssuedAt(this ClaimsPrincipal? claimsPrincipal)
    {
        return GetNumericDateClaim(claimsPrincipal, GachnangClaimTypes.IssuedAt);
    }

    /// <summary>Gets the JWT not before time.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the not before time from. </param>
    /// <returns>The not before time as a <see cref="DateTimeOffset" />, or <see langword="null" /> if not present.</returns>
    public static DateTimeOffset? GetNotBefore(this ClaimsPrincipal? claimsPrincipal)
    {
        return GetNumericDateClaim(claimsPrincipal, GachnangClaimTypes.NotBefore);
    }

    /// <summary>Gets the JWT ID.</summary>
    /// <param name="claimsPrincipal">The <see cref="ClaimsPrincipal" /> to get the JWT ID from. </param>
    /// <returns>The JWT ID as a <see cref="string" />, or <see langword="null" /> if not present.</returns>
    public static string? GetJwtId(this ClaimsPrincipal? claimsPrincipal)
    {
        return claimsPrincipal?.FindFirst(GachnangClaimTypes.JwtId)?.Value;
    }

    private static DateTimeOffset? GetNumericDateClaim(ClaimsPrincipal? claimsPrincipal, string claimType)
    {
        string? value = claimsPrincipal?.FindFirst(claimType)?.Value;
        return value != null && long.TryParse(value, CultureInfo.InvariantCulture, out long seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
    }
}
