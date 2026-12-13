namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a single claim of a user.</summary>
public sealed class ClaimDto
{
    /// <summary>The type of the claim.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>The value of the claim.</summary>
    public string Value { get; set; } = string.Empty;
}
