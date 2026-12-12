using StronglyTypedIds;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the identifier of a user-tenant-role association between a user-tenant association and a role.</summary>
[StronglyTypedId(Template.Guid)]
public readonly partial struct AuthUserTenantRoleId;
