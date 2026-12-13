using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthPersonalAccessTokens;

/// <summary>Represents a repository for managing personal access tokens in the authentication and authorization system.</summary>
public interface IAuthPersonalAccessTokenRepository : IRepository<AuthPersonalAccessToken, AuthPersonalAccessTokenId>,
    IConcurrencyTokenRepository<AuthPersonalAccessToken>
{
    /// <summary>Gets a list of personal access tokens for the specified user.</summary>
    /// <param name="authUserId">The identifier of the user whose tokens should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthPersonalAccessToken>> GetByUserIdAsync(
        Guid authUserId,
        CancellationToken cancellationToken = default);
}
