using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Defines a claim that is granted to all users within a role.
///     <para>
///         Normally, this is used to store information about the user. We will generally not use it, we only add it
///         because the Identity expects it.
///     </para>
/// </summary>
/// <remarks>The <see cref="IdentityRoleClaim{TKey}.Id" /> is sadly predefined as a <see langword="int" />.</remarks>
public sealed class AuthRoleClaim : IdentityRoleClaim<Guid>,
    IAuthRoleClaim<Guid>,
    IHasHistory<int>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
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
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
