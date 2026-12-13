namespace Gachnang.Auth.AuthTenants;

/// <summary>Data transfer object for creating a new tenant.</summary>
public class AuthTenantCreateDto : IAuthTenant
{
    /// <inheritdoc />
    public string TenantName { get; set; } = string.Empty;
}
