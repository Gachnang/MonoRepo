namespace Gachnang.Auth.AuthRights;

/// <summary>Defines the data transfer object for creating an authentication right.</summary>
public class AuthRightCreateDto : IAuthRight
{
    /// <inheritdoc />
    public string RightName { get; set; } = string.Empty;
}
