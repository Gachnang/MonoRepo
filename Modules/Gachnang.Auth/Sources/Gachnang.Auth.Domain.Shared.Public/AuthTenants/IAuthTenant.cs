namespace Gachnang.Auth.AuthTenants;

/// <summary>
///     Represents a tenant in the authentication system.
///     <para>
///         A Tenant represents a distinct and isolated environment within the authentication system, usually
///         corresponding to a customer with multiple users. It's a group of users who share the same data.
///     </para>
/// </summary>
public interface IAuthTenant
{
    /// <summary>Gets or sets the name of the tenant.
    ///     <para>It's the human-readable id of the tenant.</para>
    /// </summary>
    string TenantName { get; set; }
}
