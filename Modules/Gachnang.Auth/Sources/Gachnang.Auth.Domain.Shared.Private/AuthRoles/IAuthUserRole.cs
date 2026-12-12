namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a user role entity that represents the association between a user and a role.</summary>
public interface IAuthUserRole<TUserId, TRoleId>
{
    /// <summary>Gets or sets the identifier of the user that is linked to a role.</summary>
    TUserId UserId { get; set; }

    /// <summary>Gets or sets the identifier of the role that is linked to the user.</summary>
    TRoleId RoleId { get; set; }
}
