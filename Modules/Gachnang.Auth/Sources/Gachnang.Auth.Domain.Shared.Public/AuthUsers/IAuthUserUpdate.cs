namespace Gachnang.Auth.AuthUsers;

/// <summary>
///     Represents the changeable properties of a user in the authentication system. The email address is deliberately
///     not part of it: an email is set at creation and its confirmation is only ever done by the logged in user itself
///     with a token, because it is the second factor channel.
/// </summary>
public interface IAuthUserUpdate
{
    /// <summary>Gets or sets the username for this user.</summary>
    string? UserName { get; set; }

    /// <summary>Gets or sets a telephone number for the user.</summary>
    string? PhoneNumber { get; set; }

    /// <summary>Gets or sets a flag indicating if a user has confirmed their telephone address.</summary>
    /// <value>True if the telephone number has been confirmed, otherwise false.</value>
    bool PhoneNumberConfirmed { get; set; }

    /// <summary>Gets or sets the date and time, in UTC, when any user lockout ends.</summary>
    /// <remarks>A value in the future means the user is currently locked out.</remarks>
    DateTimeOffset? LockoutEnd { get; set; }

    /// <summary>
    ///     Gets or sets a flag indicating if the user could be locked out.
    ///     <para>
    ///         This is a security feature to enable a user to be locked out after a specified number of failed access
    ///         attempts. It is a risk to set this to <see langword="false" />.
    ///     </para>
    /// </summary>
    /// <value>True if the user could be locked out, otherwise false.</value>
    bool LockoutEnabled { get; set; }
}
