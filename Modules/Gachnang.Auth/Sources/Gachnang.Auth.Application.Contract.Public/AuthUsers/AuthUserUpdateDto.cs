using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthUsers;

/// <summary>
///     Defines the data transfer object for updating an authentication user. The email address is not changeable
///     through this surface: it is set at creation and only ever confirmed by the logged in user itself with a token.
/// </summary>
public sealed class AuthUserUpdateDto : IAuthUserUpdate, IHasConcurrencyToken
{
    /// <inheritdoc />
    public string? UserName { get; set; }

    /// <inheritdoc />
    public string? PhoneNumber { get; set; }

    /// <inheritdoc />
    public bool PhoneNumberConfirmed { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <inheritdoc />
    public bool LockoutEnabled { get; set; }

    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
