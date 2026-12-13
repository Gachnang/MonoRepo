using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

namespace Gachnang.Core.Identity;

/// <summary>Defines the authentication states value.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Public framework API of the authentication flow context (IAuthenticationState : IContextValue<AuthenticationStateValue?>): the constructor stores the delegated principal for consumers of the public surface; no reader exists inside the solution.")]
public sealed class AuthenticationStateValue
{
    /// <summary>Initializes a new instance of the <see cref="AuthenticationStateValue" /> class.</summary>
    /// <param name="claimsPrincipalCurrentUser">
    ///     The <see cref="ClaimsPrincipal" /> representing the authenticated user
    ///     <see cref="ClaimsPrincipalCurrentUser" />.
    /// </param>
    /// <param name="claimsPrincipalDelegatedAccess">
    ///     The <see cref="ClaimsPrincipal" /> representing the delegated user
    ///     <see cref="ClaimsPrincipalDelegatedAccess" />.
    /// </param>
    public AuthenticationStateValue(
        ClaimsPrincipal claimsPrincipalCurrentUser,
        ClaimsPrincipal? claimsPrincipalDelegatedAccess = null)
    {
        ClaimsPrincipalCurrentUser = claimsPrincipalCurrentUser;
        ClaimsPrincipalDelegatedAccess = claimsPrincipalDelegatedAccess;
    }

    /// <summary>Gets the claims principal of the current user.</summary>
    public ClaimsPrincipal ClaimsPrincipalCurrentUser { get; }

    /// <summary>
    ///     Gets the claims principal of the delegated user, allowing its rights to be used for the request.
    ///     <para>
    ///         This user currently is in control of the requests and lends its rights to the logged-in user to request data
    ///         he is normally not allowed to but is needed for another task he is allowed to.
    ///     </para>
    /// </summary>
    public ClaimsPrincipal? ClaimsPrincipalDelegatedAccess { get; }
}
