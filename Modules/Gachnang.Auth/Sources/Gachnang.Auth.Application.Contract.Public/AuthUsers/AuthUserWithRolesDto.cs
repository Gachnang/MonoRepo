using Gachnang.Auth.AuthRoles;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Defines the data transfer object for an authentication user with role information.</summary>
public sealed class AuthUserWithRolesDto : AuthUserDto
{
    /// <summary>Gets or sets the list of identifications of roles associated with the authentication user.</summary>
    public IReadOnlyList<AuthRoleId> RoleIds { get; set; } = [];
}
