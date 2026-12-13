namespace Gachnang.Auth.AuthRoles;

/// <summary>Provides constant values related to roles.</summary>
public static class AuthRoleConsts
{
    /// <summary>Represents the maximum allowed length for a role name.</summary>
    public const int MaxRoleNameLength = AuthConsts.MaxKeyLength;

    /// <summary>Represents the minimum allowed length for a role name.</summary>
    public const int MinRoleNameLength = 3;

    /// <summary>Represents the role name assigned to service accounts.</summary>
    public const string ServiceAccountRoleName = "ServiceAccounts";
}
