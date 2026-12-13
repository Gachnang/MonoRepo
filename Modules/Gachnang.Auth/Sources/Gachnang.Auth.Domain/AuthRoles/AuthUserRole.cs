using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Defines a user role entity that represents the association between a user and a role in the authentication and
///     authorization system.
/// </summary>
/// <remarks>Represents a user-role association.</remarks>
public sealed class AuthUserRole : IdentityUserRole<Guid>,
    IAuthUserRole<Guid, Guid>,
    IHasHistory<Guid>,
    IHasCreationTimeAndCreator,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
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
    public Guid Id { get; set; }
}
