using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Represents a user-tenant association in the authentication and authorization system.</summary>
public interface IAuthUserTenant<TUserId>
{
    /// <summary>Gets or sets the identifier of the tenant that is associated to a user.</summary>
    TenantId TenantId { get; set; }

    /// <summary>Gets or sets the identifier of the user that is associated to a tenant.</summary>
    TUserId AuthUserId { get; set; }
}
