using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the data transfer object for an authorization right.</summary>
public sealed class AuthRightDto : IAuthRight,
    IHasHistory<AuthRightId>,
    IHasConcurrencyToken,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter
{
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
