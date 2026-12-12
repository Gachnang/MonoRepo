using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a translation for an authorization role in the authentication and authorization system.</summary>
/// <remarks>Represents a localized name for a role.</remarks>
public sealed class AuthRoleTranslation : IAuthRoleTranslation,
    IHasHistory<AuthRoleTranslationId>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <summary>Gets or sets the identifier for the authentication role associated with the translation.</summary>
    public Guid AuthRoleId { get; set; }

    /// <summary>Gets or sets the translated name for this role.</summary>
    public string TranslatedName { get; set; } = string.Empty;

    /// <inheritdoc />
    public CultureCode CultureCode { get; set; }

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
    public AuthRoleTranslationId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
