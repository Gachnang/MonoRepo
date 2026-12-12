namespace Gachnang.Auth.AuthUsers;

/// <summary>Provides constant values related to user claims.</summary>
public static class AuthUserClaimConsts
{
    /// <summary>Represents the maximum allowed length for a claim type.</summary>
    public const int MaxClaimTypeLength = AuthConsts.MaxKeyLength;

    /// <summary>Represents the maximum allowed length for a claim value.</summary>
    public const int MaxClaimValueLength = AuthConsts.MaxValueLength;
}
