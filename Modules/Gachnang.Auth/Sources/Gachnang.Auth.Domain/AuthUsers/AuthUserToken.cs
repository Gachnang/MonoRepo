using Gachnang.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines an authentication token for a user in the authentication and authorization system.</summary>
/// <remarks>
///     Extends <see cref="Microsoft.AspNetCore.Identity.IdentityUserToken{TKey}" /> to represent tokens such as
///     refresh tokens or external provider tokens for a user.
/// </remarks>
public sealed class AuthUserToken : IdentityUserToken<Guid>, IEntity<Guid>
{
    /// <inheritdoc />
    public Guid Id { get; set; }
}
