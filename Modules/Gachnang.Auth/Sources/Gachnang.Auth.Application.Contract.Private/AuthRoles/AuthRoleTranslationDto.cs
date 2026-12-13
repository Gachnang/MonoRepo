using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines a translation of an authorization role.</summary>
public sealed class AuthRoleTranslationDto : IAuthRoleTranslation,
    IHasHistory<AuthRoleTranslationId>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <summary>Gets or sets the identifier for the authentication role associated with the translation.</summary>
    public AuthRoleId AuthRoleId { get; set; }

    /// <inheritdoc />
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
