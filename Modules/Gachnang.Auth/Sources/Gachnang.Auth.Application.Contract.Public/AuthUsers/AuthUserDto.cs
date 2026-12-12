using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines the data transfer object for an authentication user.</summary>
public class AuthUserDto : IAuthUser,
    IHasConcurrencyToken,
    IHasHistory<UserId>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IOwnedByTenant
{
    /// <inheritdoc />
    public string? UserName { get; set; }

    /// <inheritdoc />
    public string? Email { get; set; }

    /// <inheritdoc />
    public bool EmailConfirmed { get; set; }

    /// <inheritdoc />
    public string? PhoneNumber { get; set; }

    /// <inheritdoc />
    public bool PhoneNumberConfirmed { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LockoutEnd { get; set; }

    /// <inheritdoc />
    public bool LockoutEnabled { get; set; }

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
    public UserId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }

    /// <inheritdoc />
    public TenantId? TenantId { get; set; }
}
