using StronglyTypedIds;

namespace Gachnang.Core.StronglyTypedIds;

/// <summary>Defines the identifier of a tenant.</summary>
[StronglyTypedId(Template.Guid)]
public readonly partial struct TenantId;
