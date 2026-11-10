namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents the data to verify a two factor token of the current user.</summary>
public sealed class AuthUserTwoFactorVerificationDto
{
    /// <summary>The provider the two factor token was generated for.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>The two factor token to verify.</summary>
    public string Token { get; set; } = string.Empty;
}
