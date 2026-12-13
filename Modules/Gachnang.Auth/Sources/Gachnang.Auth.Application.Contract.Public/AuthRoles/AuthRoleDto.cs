using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the data transfer object for an authentication role.</summary>
public class AuthRoleDto : IAuthRole,
    IHasHistory<AuthRoleId>,
    IHasConcurrencyToken,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter
{
    /// <summary>Gets or sets the translated name for this role.</summary>
    public string? TranslatedName { get; set; }

    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool IsPublic { get; set; }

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
    public AuthRoleId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
