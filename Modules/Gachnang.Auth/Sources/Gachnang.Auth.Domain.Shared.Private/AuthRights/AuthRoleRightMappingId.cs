using StronglyTypedIds;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the identifier of a relation between two role to inherit rights.</summary>
[StronglyTypedId(Template.Guid)]
public readonly partial struct AuthRoleRightMappingId;
