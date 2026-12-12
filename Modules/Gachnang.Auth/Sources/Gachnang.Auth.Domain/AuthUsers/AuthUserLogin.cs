using Gachnang.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines a user login and its associated provider in the authentication and authorization system.</summary>
/// <remarks>
///     Extends <see cref="Microsoft.AspNetCore.Identity.IdentityUserLogin{TKey}" /> to represent external or local
///     login providers for a user.
/// </remarks>
public sealed class AuthUserLogin : IdentityUserLogin<Guid>, IEntity<Guid>
{
    /// <inheritdoc />
    public Guid Id { get; set; }
}
