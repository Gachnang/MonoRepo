using Gachnang.Core.Entities;

namespace Gachnang.Auth.AuthRights;

/// <summary>
///     Defines the mapped and resolved relation between a role and a right in the authentication and authorization
///     system.
/// </summary>
/// <remarks>Represents the resolved mapping between a role and a right for faster access and querying.</remarks>
public sealed class AuthRoleRightMapping : IEntity<AuthRoleRightMappingId>, IAuthRoleRight<Guid>, IHasConcurrencyToken
{
    /// <inheritdoc />
    public Guid AuthRoleId { get; set; }

    /// <inheritdoc />
    public AuthRightId AuthRightId { get; set; }

    /// <inheritdoc />
    public AuthRoleRightMappingId Id { get; set; }

    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
