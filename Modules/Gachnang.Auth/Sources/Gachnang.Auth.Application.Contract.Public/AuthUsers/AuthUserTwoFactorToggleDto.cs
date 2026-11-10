namespace Gachnang.Auth.AuthUsers;

/// <summary>Switches two factor authentication of the current user and carries the proof needed to do it.</summary>
public sealed class AuthUserTwoFactorToggleDto
{
    /// <summary>Whether the second factor should be enabled.</summary>
    public bool Enabled { get; set; }

    /// <summary>The current password, required when the second factor gets disabled.</summary>
    public string? CurrentPassword { get; set; }
}
