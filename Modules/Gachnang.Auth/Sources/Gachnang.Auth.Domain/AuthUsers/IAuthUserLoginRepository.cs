using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a repository for managing user logins in the authentication and authorization system.</summary>
public interface IAuthUserLoginRepository : IRepository<AuthUserLogin, Guid>
{
    /// <summary>Gets a list of user logins for the specified user.</summary>
    /// <param name="userId">The identifier of the user whose logins should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserLogin>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
