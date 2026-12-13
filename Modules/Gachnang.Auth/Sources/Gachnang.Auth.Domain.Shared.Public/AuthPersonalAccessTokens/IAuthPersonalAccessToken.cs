namespace Gachnang.Auth.AuthPersonalAccessTokens;

/// <summary>Represents a personal access token for a user, used for programmatic access.</summary>
public interface IAuthPersonalAccessToken
{
    /// <summary>Gets or sets the user this token belongs to.</summary>
    Guid AuthUserId { get; set; }

    /// <summary>Gets or sets the display name for the token.</summary>
    string TokenName { get; set; }

    /// <summary>Gets or sets the expiration date/time of the token.</summary>
    DateTimeOffset? Expiration { get; set; }
}
