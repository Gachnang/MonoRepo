using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a repository for managing authentication tokens for a user.</summary>
public interface IAuthUserTokenRepository : IRepository<AuthUserToken, Guid>
{
    /// <summary>Gets the authentication token for a user based on the specified parameters.</summary>
    /// <param name="userId">The <see cref="Microsoft.AspNetCore.Identity.IdentityUserToken{Guid}.UserId" />.</param>
    /// <param name="loginProvider">The <see cref="Microsoft.AspNetCore.Identity.IdentityUserToken{Guid}.LoginProvider" />.</param>
    /// <param name="name">The <see cref="Microsoft.AspNetCore.Identity.IdentityUserToken{Guid}.Name" />.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserToken?> GetAsync(
        Guid userId,
        string loginProvider,
        string name,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
