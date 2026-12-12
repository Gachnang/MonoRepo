namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines the data transfer object for creating an authentication user.</summary>
public class AuthUserCreateDto : IAuthUser
{
    /// <inheritdoc />
    public string? UserName { get; set; }

    /// <inheritdoc />
    public string? Email { get; set; }

    /// <inheritdoc />
    public bool EmailConfirmed { get; set; }

    /// <inheritdoc />
    public string? PhoneNumber { get; set; }

    /// <inheritdoc />
    public bool PhoneNumberConfirmed { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <inheritdoc />
    public bool LockoutEnabled { get; set; }
}
