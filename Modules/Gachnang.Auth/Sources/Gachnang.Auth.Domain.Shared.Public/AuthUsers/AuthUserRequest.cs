using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines a filtered pagination request for <see cref="IAuthUser" />.</summary>
public class AuthUserRequest : PagedRequest
{
    /// <summary>Any text fields should contain this value.</summary>
    public string? FullText { get; set; }

    /// <summary>The <see cref="IAuthUser.UserName" /> should contain this value.</summary>
    public string? UserName { get; set; }

    /// <summary>The <see cref="IAuthUser.Email" /> should contain this value.</summary>
    public string? Email { get; set; }

    /// <summary>The <see cref="IAuthUser.PhoneNumber" /> should contain this value.</summary>
    public string? PhoneNumber { get; set; }

    /// <summary>The <see cref="Gachnang.Core.Entities.IOwnedByTenant" /> should contain this value.
    ///     <para>This property needs additional rights of the current user, otherwise it will not be used for filtering.</para>
    /// </summary>
    public TenantId? TenantId { get; set; }
}