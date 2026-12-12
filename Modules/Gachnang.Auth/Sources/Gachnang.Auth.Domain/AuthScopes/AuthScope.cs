using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using OpenIddict.EntityFrameworkCore.Models;

namespace Gachnang.Auth.AuthScopes;

/// <summary>Defines an authorization scope in the authentication and authorization system.</summary>
/// <remarks>
///     Extends <see cref="OpenIddictEntityFrameworkCoreScope{TKey}" /> with additional properties and interfaces to
///     support history tracking, creation, modification, and deletion metadata.
/// </remarks>
public sealed class AuthScope : OpenIddictEntityFrameworkCoreScope<Guid>,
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
