using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRoles;

/// <summary>Represents a repository for managing role translations.</summary>
public interface IAuthRoleTranslationRepository : IHistoryRepository<AuthRoleTranslation, AuthRoleTranslationId>,
    IConcurrencyTokenRepository<AuthRoleTranslation>
{
    /// <summary>Gets a list of role translations by the specified role identifier <paramref name="roleId" />.</summary>
    /// <param name="roleId">The identifier of the role.</param>
    /// <param name="asNoTracking">If true, does not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleTranslation>> GetByRoleIdAsync(
        Guid roleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a role translation by the specified role identifier <paramref name="roleId" /> and translation identifier
    ///     <paramref name="authRoleTranslationId" />.
    /// </summary>
    /// <param name="roleId">The identifier of the role.</param>
    /// <param name="authRoleTranslationId">The identifier of the role translation.</param>
    /// <param name="asNoTracking">If true, does not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthRoleTranslation?> GetByRoleIdAndTranslationIdAsync(
        Guid roleId,
        AuthRoleTranslationId authRoleTranslationId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);
}
