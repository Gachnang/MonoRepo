using System.Globalization;
using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines a user within the authentication and authorization system.</summary>
/// <remarks>
///     Extends <see cref="Microsoft.AspNetCore.Identity.IdentityUser{TKey}" /> with additional properties and
///     interfaces to support history tracking, creation, modification, and deletion metadata.
/// </remarks>
public sealed class AuthUser : IdentityUser<Guid>,
    IAuthUser,
    IHasHistory<Guid>,
    IHasCreationTimeAndCreator,
    IHasLastModificationTimeAndLastModifier,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <summary>Gets or sets the preferred username for the user. Used for display purposes.</summary>
    public string? PreferredUsername { get; set; }

    /// <inheritdoc />
    public override string? ConcurrencyStamp
    {
        get => ConcurrencyToken.ToString(CultureInfo.InvariantCulture);
        set
        {
            if (long.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out long val))
            {
                ConcurrencyToken = val;
            }
        }
    }

    /// <summary>
    ///     Gets or sets the list of tenants associated with the user. Used to determine tenant-specific access and
    ///     permissions.
    /// </summary>
    public List<AuthUserTenant> UserTenants { get; set; } = new();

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
