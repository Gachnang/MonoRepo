namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a user in the authentication system.</summary>
public interface IAuthUser
{
    /// <summary>Gets or sets the username for this user.</summary>
    string? UserName { get; set; }

    /// <summary>Gets or sets the email address for this user.</summary>
    string? Email { get; set; }

    /// <summary>Gets or sets a flag indicating if a user has confirmed their email address.</summary>
    /// <value>True if the email address has been confirmed, otherwise false.</value>
    bool EmailConfirmed { get; set; }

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
