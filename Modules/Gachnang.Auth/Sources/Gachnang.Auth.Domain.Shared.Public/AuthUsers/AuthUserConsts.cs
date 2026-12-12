namespace Gachnang.Auth.AuthUsers;

/// <summary>Provides constant values related to users.</summary>
public static class AuthUserConsts
{
    /// <summary>Represents the maximum allowed length for a username.</summary>
    public const int MaxUserNameLength = AuthConsts.MaxValueLength;

    /// <summary>Represents the minimum allowed length for a username.</summary>
    public const int MinUserNameLength = 3;

    /// <summary>Represents the maximum allowed length for an email.</summary>
    public const int MaxEmailLength = AuthConsts.MaxValueLength;

    /// <summary>Represents the minimum allowed length for an email.</summary>
    public const int MaxPhoneNumberLength = AuthConsts.MaxValueLength;

    /// <summary>Represents the maximum allowed length for a preferred username.</summary>
    public const int MaxPreferredUserNameLength = AuthConsts.MaxValueLength;

    /// <summary>Represents the minimum allowed length for a preferred username.</summary>
    public const int MinPreferredUserNameLength = 3;

    /// <summary>Represents the maximum allowed length of a claim type.</summary>
    public const int MaxClaimTypeLength = AuthConsts.MaxValueLength;

    /// <summary>Represents the maximum allowed length of a claim value.</summary>
    public const int MaxClaimValueLength = AuthConsts.MaxValueLength;
}
