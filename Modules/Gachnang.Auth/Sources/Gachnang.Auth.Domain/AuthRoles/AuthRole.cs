using Gachnang.Core.Entities;
using Gachnang.Core.Localization;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a role within the authentication and authorization system.</summary>
/// <remarks>
///     Extends <see cref="Microsoft.AspNetCore.Identity.IdentityRole{TKey}" /> with additional properties and
///     interfaces to support history tracking, creation, modification, and deletion metadata.
/// </remarks>
public sealed class AuthRole : IdentityRole<Guid>,
#pragma warning disable CS8766 // Nullability doesn't match implicitly implemented member : We're forcing that the name is not null regardless of the base class (MS)
    IAuthRole,
#pragma warning restore CS8766
    IHasHistory<Guid>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IMultiLingualObject<AuthRoleTranslation>,
    IHasConcurrencyToken
{
    /// <inheritdoc />
    public bool IsPublic { get; set; }

    /// <inheritdoc cref="IAuthRole.Name" />
    /// <remarks>Nullability doesn't match implicitly implemented member: Name is always non-null.</remarks>
#pragma warning disable CS8765
    public override string Name
    {
        get => base.Name ?? string.Empty;
        set => base.Name = value;
    }
#pragma warning restore CS8765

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

    /// <inheritdoc />
    public List<AuthRoleTranslation> Translations { get; set; } = [];
}
