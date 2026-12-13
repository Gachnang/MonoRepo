using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Entities;

/// <summary>Represents entity which is owned by a tenant.
///     <para>Only users of the tenant who has created this entity can select, update or delete it.</para>
/// </summary>
public interface IOwnedByTenant
{
    /// <summary>Gets or sets the identifier of the tenant who owns this entity.</summary>
    TenantId? TenantId { get; set; }
}
