namespace Gachnang.Auth.AuthTenants;

/// <summary>Provides constant values related to tenants.</summary>
public static class TenantConsts
{
    /// <summary>Represents the maximum allowed length for a tenant-name.</summary>
    public const int MaxTenantNameLength = AuthConsts.MaxKeyLength;

    /// <summary>Represents the minimum allowed length for a tenant-name.</summary>
    public const int MinTenantNameLength = 3;
}
