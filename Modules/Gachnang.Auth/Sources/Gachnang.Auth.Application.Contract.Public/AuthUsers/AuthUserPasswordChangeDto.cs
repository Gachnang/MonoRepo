namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents the data to change the password of the current user.</summary>
public sealed class AuthUserPasswordChangeDto
{
    /// <summary>The current password of the user.</summary>
    public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>The new password for the user.</summary>
    public string NewPassword { get; set; } = string.Empty;
}
