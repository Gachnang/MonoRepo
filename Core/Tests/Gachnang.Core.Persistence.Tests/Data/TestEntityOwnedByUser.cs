using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Data;

/// <summary>Represents a test entity which is owned by a user.</summary>
public class TestEntityOwnedByUser : ITestEntity, IOwnedByUser
{
    /// <inheritdoc />
    public UserId? UserId { get; set; }

    /// <inheritdoc />
    public TestEntityId Id { get; set; }

    /// <inheritdoc />
    // ReSharper disable once EntityFramework.ModelValidation.UnlimitedStringLength
    public string Value { get; set; } = string.Empty;
}
