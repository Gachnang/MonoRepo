using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Defines a tenant in the authentication and authorization system.</summary>
/// <remarks>
///     A tenant represents a distinct and isolated environment, usually corresponding to a customer with multiple
///     users. It is a group of users who share the same data.
/// </remarks>
public sealed class AuthTenant : IAuthTenant,
    IHasHistory<TenantId>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <summary>
    ///     Gets or sets the normalized name for this tenant. Used for case-insensitive comparisons and searches. This is
    ///     the normalized version of <see cref="TenantName" /> and is only in upper case characters.
    /// </summary>
    [PersonalData]
    public string NormalizedTenantName { get; set; } = string.Empty;

    /// <summary>Gets or sets the name for this tenant.</summary>
    [PersonalData]
    public string TenantName { get; set; } = string.Empty;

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
    public TenantId Id { get; set; }

    /// <inheritdoc />
    public DateTimeOffset? LastModificationTime { get; set; }

    /// <inheritdoc />
    public UserId? LastModifierId { get; set; }
}
