using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents a repository for managing the inheritance of between two role to inherit rights.</summary>
public interface IAuthRoleRoleRightRepository : IHistoryRepository<AuthRoleRoleRight, AuthRoleRoleRightId>,
    IConcurrencyTokenRepository<AuthRoleRoleRight>
{
    /// <summary>Get the Role-RoleRight-Association with the specified <paramref name="parentRoleId" />.</summary>
    /// <param name="parentRoleId">The identifier of the parents role whose association should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRoleRight>> GetByParentRoleIdAsync(
        Guid parentRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Get the Role-RoleRight-Association with the specified <paramref name="parentRoleId" /> with current unsaved
    ///     changes.
    /// </summary>
    /// <param name="parentRoleId">The identifier of the parents role whose association should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRoleRight>> GetByParentRoleIdWithLocalChangesAsync(
        Guid parentRoleId,
        CancellationToken cancellationToken = default);

    /// <summary>Get the Role-RoleRight-Association with the specified <paramref name="childRoleId" />.</summary>
    /// <param name="childRoleId">The identifier of the child role whose association should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRoleRight>> GetByChildRoleIdAsync(
        Guid childRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Get the Role-RoleRight-Association with the specified <paramref name="parentRoleId" /> and
    ///     <paramref name="childRoleId" />.
    /// </summary>
    /// <param name="parentRoleId">The identifier of the parents role whose association should be retrieved.</param>
    /// <param name="childRoleId">The identifier of the child role whose association should be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<AuthRoleRoleRight?> GetByParentRoleIdAndChildRoleIdAsync(
        Guid parentRoleId,
        Guid childRoleId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Get the Role-RoleRight-Association with the specified <paramref name="childRoleId" /> recursively with current
    ///     unsaved changes.
    ///     <para>Gets parents, grand-parents, grand-grand-parents, etc. roles too.</para>
    /// </summary>
    /// <param name="childRoleId">The identifier of the child role whose association should be retrieved.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthRoleRoleRight>> GetByChildRoleIdRecursiveWithLocalChangesAsync(
        Guid childRoleId,
        CancellationToken cancellationToken = default);
}
