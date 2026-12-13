using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents a right that is granted to all users within a role.</summary>
public sealed class AuthRoleRightDto : IAuthRoleRight<AuthRoleId>,
    IHasHistory<AuthRoleRightId>,
    IHasConcurrencyToken,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter
{
    /// <inheritdoc />
    public AuthRoleId AuthRoleId { get; set; }

    /// <inheritdoc />
    public AuthRightId AuthRightId { get; set; }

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
    public AuthRoleRightId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
