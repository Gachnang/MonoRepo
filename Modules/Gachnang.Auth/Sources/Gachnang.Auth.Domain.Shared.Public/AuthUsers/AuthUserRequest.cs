using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines a filtered pagination request for <see cref="IAuthUser" />.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Query-model DTO bound by ASP.NET Core from the query string on the generated [AsParameters] endpoint: the binder writes the settable properties by reflection; the getters are read by the generated Refit stub and by AuthUserRepository (TenantId filter).")]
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
