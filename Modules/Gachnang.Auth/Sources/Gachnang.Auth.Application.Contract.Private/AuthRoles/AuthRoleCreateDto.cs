namespace Gachnang.Auth.AuthRoles;

/// <summary>Defines the data transfer object for creating an authentication role.</summary>
public class AuthRoleCreateDto : IAuthRole
{
    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public bool IsPublic { get; set; }
}
