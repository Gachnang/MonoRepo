using StronglyTypedIds;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Defines the identifier of a user-tenant association.</summary>
[StronglyTypedId(Template.Guid)]
public readonly partial struct AuthUserTenantId;
