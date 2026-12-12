using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthPersonalAccessTokens;

/// <summary>Defines a personal access token for a user, used for programmatic access.</summary>
public sealed class AuthPersonalAccessToken : IEntity<AuthPersonalAccessTokenId>,
    IAuthPersonalAccessToken,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <summary>Gets or sets the actual token string.</summary>
    [ProtectedPersonalData]
    public string Token { get; set; } = string.Empty;

    /// <inheritdoc />
    public Guid AuthUserId { get; set; }

    /// <inheritdoc />
    public string TokenName { get; set; } = null!;

    /// <inheritdoc />
    public DateTimeOffset? Expiration { get; set; }

    /// <inheritdoc />
    public AuthPersonalAccessTokenId Id { get; set; }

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
