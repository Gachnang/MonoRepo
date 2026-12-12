using Gachnang.Core.Pagination;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a filtered pagination request for roles.</summary>
public class AuthRoleRequest : PagedRequest
{
    /// <summary>The <see cref="IAuthRole.Name" /> should contain this value.</summary>
    public string? Name { get; set; }
}
