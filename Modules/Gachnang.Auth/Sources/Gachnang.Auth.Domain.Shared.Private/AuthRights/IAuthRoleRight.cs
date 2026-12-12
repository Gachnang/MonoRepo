namespace Gachnang.Auth.AuthRights;

/// <summary>Represents a right that is granted to all users within a role.</summary>
public interface IAuthRoleRight<TRoleId>
{
    /// <summary>Gets or sets the identifier of the role.</summary>
    TRoleId AuthRoleId { get; set; }

    /// <summary>Gets or sets the identifier of the right.</summary>
    AuthRightId AuthRightId { get; set; }
}
