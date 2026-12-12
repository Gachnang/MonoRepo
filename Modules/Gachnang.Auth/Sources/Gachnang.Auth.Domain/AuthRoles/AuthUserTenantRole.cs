using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Defines a user-tenant-role association between a user-tenant association and a role in the authentication and
///     authorization system.
/// </summary>
/// <remarks>Represents the link between a user-tenant association and a role.</remarks>
public sealed class AuthUserTenantRole : IAuthUserTenantRole<Guid>,
    IHasHistory<AuthUserTenantRoleId>,
    IHasCreationTimeAndCreator,
    IHasDeletionTimeAndDeleter,
    IHasConcurrencyToken
{
    /// <inheritdoc />
    public Guid AuthRoleId { get; set; }

    /// <inheritdoc />
    public AuthUserTenantId AuthUserTenantId { get; set; }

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
    public AuthUserTenantRoleId Id { get; set; }
}
