using System.Security.Claims;
using Gachnang.Auth.AuthAuthorizations;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Provides an abstraction for a factory to create a <see cref="ClaimsPrincipal" /> from a user.</summary>
public interface IAuthUserClaimsPrincipalFactory : IUserClaimsPrincipalFactory<AuthUser>
{
    /// <summary>Creates a <see cref="ClaimsPrincipal" /> from a user asynchronously.</summary>
    /// <param name="user">The user to create a <see cref="ClaimsPrincipal" /> from.</param>
    /// <param name="authenticationType">The type of authentication used. <see cref="ClaimsIdentity.AuthenticationType" />.</param>
    /// <param name="userTenant">The tenant of the user.</param>
    /// <returns>
    ///     The <see cref="Task" /> that represents the asynchronous creation operation, containing the created
    ///     <see cref="ClaimsPrincipal" />.
    /// </returns>
    Task<ClaimsPrincipal> CreateAsync(AuthUser user, string? authenticationType, AuthUserTenant? userTenant = null);

    /// <summary>Adds claims to the given <see cref="ClaimsIdentity" /> for the specified user.</summary>
    /// <param name="identity">The identity to add the claims.</param>
    /// <param name="user">The user to add claims for.</param>
    /// <param name="authAuthorization">The authorization information for the user.</param>
    /// <param name="userTenant">The tenant information for the user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    ValueTask AddClaimsAsync(
        ClaimsIdentity identity,
        AuthUser user,
        AuthAuthorization? authAuthorization = null,
        AuthUserTenant? userTenant = null,
        CancellationToken cancellationToken = default);
}
