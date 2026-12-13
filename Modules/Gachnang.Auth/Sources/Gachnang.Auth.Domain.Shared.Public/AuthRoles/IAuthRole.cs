namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a role within the authentication system.</summary>
public interface IAuthRole
{
    /// <summary>Gets or sets the internal name for this role.</summary>
    string Name { get; set; }

    /// <summary>Gets or sets a value indicating whether this role is publicly available.
    ///     <para>Only publicly available roles can be assigned to users from a public domain.</para>
    /// </summary>
    bool IsPublic { get; set; }
}
