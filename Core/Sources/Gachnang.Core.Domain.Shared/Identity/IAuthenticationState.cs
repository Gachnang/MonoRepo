using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Context;
using Gachnang.Core.StronglyTypedIds;

// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library Public API

namespace Gachnang.Core.Identity;

/// <summary>Represents the authentication state of the current user.</summary>
public interface IAuthenticationState : IContextValue<AuthenticationStateValue?>, IAuthorisation
{
    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetIsAuthenticated" />
    [MemberNotNullWhen(true, nameof(UserId), nameof(UserName))]
    bool IsAuthenticated { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetUserId" />
    UserId? UserId { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetUserName" />
    string? UserName { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetEmail" />
    string? Email { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetEmailVerified" />
    bool EmailVerified { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetTenantId" />
    TenantId? TenantId { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetTenantName" />
    string? TenantName { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetIsImpersonator" />
    [MemberNotNullWhen(true, nameof(ImpersonatorUserId), nameof(ImpersonatorUserName))]
    bool IsImpersonator { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetImpersonatorUserId" />
    UserId? ImpersonatorUserId { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetImpersonatorUserName" />
    string? ImpersonatorUserName { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetImpersonatorTenantId" />
    TenantId? ImpersonatorTenantId { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetImpersonatorTenantName" />
    string? ImpersonatorTenantName { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetRoles" />
    string[] Roles { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetExpirationTime" />
    DateTimeOffset? ExpirationTime { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetIssuedAt" />
    DateTimeOffset? IssuedAt { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetNotBefore" />
    DateTimeOffset? NotBefore { get; }

    /// <inheritdoc cref="Extensions.ClaimsPrincipalExtensions.GetJwtId" />
    string? JwtId { get; }

    /// <summary>Returns a value that indicates whether the user is in the specified role.</summary>
    /// <param name="roleName">The role for which to check.</param>
    /// <returns><see langword="true" /> if claims principal is in the specified role; otherwise, <see langword="false" />.</returns>
    bool IsInRole(string roleName);
}
