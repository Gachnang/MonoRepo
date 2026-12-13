using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines a right in the authentication and authorization system.</summary>
/// <remarks>Represents a permission or capability that can be assigned to roles.</remarks>
public sealed class AuthRight : IAuthRight,
    IHasHistory<AuthRightId>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <summary>Gets or sets the normalized name for this right. Used for case-insensitive lookups and comparisons.</summary>
    public string NormalizedRightName { get; set; } = string.Empty;

    /// <inheritdoc />
    public string RightName { get; set; } = string.Empty;

    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreationTime { get; set; }

    /// <inheritdoc />
    public UserId? CreatorId { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? DeletionTime { get; set; }

    /// <inheritdoc />
    public UserId? DeleterId { get; set; }

    /// <inheritdoc />
    public AuthRightId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
