using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthTokens;
using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using OpenIddict.EntityFrameworkCore.Models;

namespace Gachnang.Auth.AuthApplications;

/// <summary>Defines an authentication application within the authentication and authorization system.</summary>
/// <remarks>Extends OpenIddict's application entity with additional properties.</remarks>
public sealed class AuthApplication : OpenIddictEntityFrameworkCoreApplication<Guid, AuthAuthorization, AuthToken>,
    IHasHistory<Guid>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter
{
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
