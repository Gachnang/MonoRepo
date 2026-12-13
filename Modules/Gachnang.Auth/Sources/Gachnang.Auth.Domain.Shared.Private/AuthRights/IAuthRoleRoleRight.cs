namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the inheritance of between two role to inherit rights.
///     <para>Rights of a parent role is granted to all users within another child role.</para>
/// </summary>
public interface IAuthRoleRoleRight<TRoleId>
{
    /// <summary>Gets the unique identifier of the parent role.</summary>
    TRoleId ParentRoleId { get; set; }

    /// <summary>Gets the unique identifier of the child role.</summary>
    TRoleId ChildRoleId { get; set; }
}
