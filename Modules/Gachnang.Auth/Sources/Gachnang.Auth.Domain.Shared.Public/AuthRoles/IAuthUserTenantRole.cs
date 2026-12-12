using Gachnang.Auth.AuthTenants;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a user-tenant-role association between a user-tenant association and a role.</summary>
public interface IAuthUserTenantRole<TRoleId>
{
    /// <summary>Gets or sets the identifier of the role that is associated with the user-tenant association.</summary>
    TRoleId AuthRoleId { get; set; }

    /// <summary>Gets or sets the identifier of the user-tenant association that is associated to the role.</summary>
    AuthUserTenantId AuthUserTenantId { get; set; }
}
