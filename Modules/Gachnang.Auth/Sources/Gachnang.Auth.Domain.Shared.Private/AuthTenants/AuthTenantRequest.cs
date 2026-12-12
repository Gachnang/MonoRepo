using Gachnang.Core.Pagination;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Defines a filtered pagination request for <see cref="IAuthTenant" />.</summary>
public sealed class AuthTenantRequest : PagedRequest
{
    /// <summary>The <see cref="IAuthTenant.TenantName" /> should contain this value.</summary>
    public string? TenantName { get; set; }
}
