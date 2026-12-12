using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRights;

/// <summary>
///     Defines the inheritance relationship between two roles to inherit rights in the authentication and
///     authorization system.
/// </summary>
/// <remarks>Rights of a parent role are granted to all users within another child role.</remarks>
public sealed class AuthRoleRoleRight : IAuthRoleRoleRight<Guid>,
    IHasHistory<AuthRoleRoleRightId>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <inheritdoc />
    public Guid ParentRoleId { get; set; }

    /// <inheritdoc />
    public Guid ChildRoleId { get; set; }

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
    public AuthRoleRoleRightId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
