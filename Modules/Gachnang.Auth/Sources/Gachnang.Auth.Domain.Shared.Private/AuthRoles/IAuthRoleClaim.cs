namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a claim that is granted to all users within a role.</summary>
public interface IAuthRoleClaim<TRoleKey>
{
    /// <summary>Gets or sets the of the primary key of the role associated with this claim.</summary>
    TRoleKey RoleId { get; set; }

    /// <summary>Gets or sets the claim type for this claim.</summary>
    string? ClaimType { get; set; }

    /// <summary>Gets or sets the claim value for this claim.</summary>
    string? ClaimValue { get; set; }
}
