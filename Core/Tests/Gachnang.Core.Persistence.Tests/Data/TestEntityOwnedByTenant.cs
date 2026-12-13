using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Data;

/// <summary>Represents a test entity which is owned by a tenant.</summary>
public class TestEntityOwnedByTenant : ITestEntity, IOwnedByTenant
{
    /// <inheritdoc />
    public TenantId? TenantId { get; set; }

    /// <inheritdoc />
    public TestEntityId Id { get; set; }

    /// <inheritdoc />
    // ReSharper disable once EntityFramework.ModelValidation.UnlimitedStringLength
    public string Value { get; set; } = string.Empty;
}
