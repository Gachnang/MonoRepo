namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents the data to reset a password with a previously sent token.</summary>
public sealed class AuthUserPasswordResetDto
{
    /// <summary>The email of the user which requests the password reset.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The token which was generated for the password reset.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>The new password for the user.</summary>
    public string NewPassword { get; set; } = string.Empty;
}
