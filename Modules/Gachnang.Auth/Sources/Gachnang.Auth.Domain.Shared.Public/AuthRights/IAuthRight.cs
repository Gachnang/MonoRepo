namespace Gachnang.Auth.AuthRights;

/// <summary>Represents a right in the authentication system.</summary>
public interface IAuthRight
{
    /// <summary>Gets or sets the name of the right.</summary>
    string RightName { get; set; }
}
