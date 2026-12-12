namespace Gachnang.Auth.AuthRoles;

/// <summary>Provides constant values related to role claims.</summary>
public static class AuthRoleClaimConsts
{
    /// <summary>Represents the maximum allowed length for a claim type.</summary>
    public const int MaxClaimTypeLength = AuthConsts.MaxKeyLength;

    /// <summary>Represents the maximum allowed length for a claim value.</summary>
    public const int MaxClaimValueLength = AuthConsts.MaxValueLength;
}
