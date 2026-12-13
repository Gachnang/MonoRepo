using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a repository for managing role claims in the authentication system.</summary>
public interface IAuthRoleClaimRepository : IHistoryRepository<AuthRoleClaim, int>,
    IConcurrencyTokenRepository<AuthRoleClaim>
{
    /// <summary>Gets a list of role claims by the specified <paramref name="roleId" />.</summary>
    /// <param name="roleId">The identifier of the role whose claims should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdAsync(Guid roleId, CancellationToken cancellationToken = default);

    /// <summary>Gets a list of role claims by the specified <paramref name="roleId" /> with current unsaved changes.</summary>
    /// <param name="roleId">The identifier of the role whose claims should be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdWithLocalChangesAsync(
        Guid roleId,
        CancellationToken cancellationToken);

    /// <summary>Gets a list of defines claims for a role per type.</summary>
    /// <param name="roleId">The identifier of the role whose claims should be retrieved.</param>
    /// <param name="claimType">The claim type.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdAndClaimTypeAsync(
        Guid roleId,
        string claimType,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a list of defines claims for a role per type with current unsaved changes.</summary>
    /// <param name="roleId">The identifier of the role whose claims should be retrieved.</param>
    /// <param name="claimType">The claim type.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleClaim>> GetByRoleIdAndClaimTypeWithLocalChangesAsync(
        Guid roleId,
        string claimType,
        CancellationToken cancellationToken);
}
