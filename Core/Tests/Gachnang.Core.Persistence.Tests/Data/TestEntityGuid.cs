using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Data;

/// <summary>Test entity for testing purposes but with a <see cref="Guid" /> as the identifier.</summary>
public class TestEntityGuid : IEntity<Guid>, IHasDeletionTime, IOwnedByUser, IOwnedByTenant
{
    /// <summary>Value of the entity.</summary>
    public string Value { get; init; } = string.Empty;

    /// <inheritdoc />
    public Guid Id { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? DeletionTime { get; set; }

    /// <inheritdoc />
    public TenantId? TenantId { get; set; }

    /// <inheritdoc />
    public UserId? UserId { get; set; }
}
