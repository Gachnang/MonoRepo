using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Repositories;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Represents a repository for managing user-tenant associations in the authentication and authorization system.</summary>
public interface IAuthUserTenantRepository : IHistoryRepository<AuthUserTenant, AuthUserTenantId>,
    IConcurrencyTokenRepository<AuthUserTenant>
{
    /// <summary>Gets a list of user-tenant associations for the specified <paramref name="tenantId" />.</summary>
    /// <param name="tenantId">The identifier of the tenant for which to retrieve the associated users.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenant>> GetByTenantIdAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user-tenant associations for the specified <paramref name="tenantId" /> with current unsaved
    ///     changes.
    /// </summary>
    /// <param name="tenantId">The identifier of the tenant for which to retrieve the associated users.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenant>> GetByTenantIdWithLocalChangesAsync(
        TenantId tenantId,
        CancellationToken cancellationToken);

    /// <summary>Gets a list of user-tenant associations for the specified <paramref name="userId" />.</summary>
    /// <param name="userId">The identifier of the user for which to retrieve the associated tenants.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenant>> GetByUserIdAsync(
        Guid userId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets a list of user-tenant associations for the specified <paramref name="userId" /> with current unsaved
    ///     changes.
    /// </summary>
    /// <param name="userId">The identifier of the user for which to retrieve the associated tenants.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AuthUserTenant>> GetByUserIdWithLocalChangesAsync(
        Guid userId,
        CancellationToken cancellationToken);

    /// <summary>Gets a user-tenant association for the specified user and tenant.</summary>
    /// <param name="userId">The identifier of the user whose tenant association is to be retrieved.</param>
    /// <param name="tenantId">The identifier of the tenant whose user association is to be retrieved.</param>
    /// <param name="asNoTracking">If set to <see langword="true" />, the change tracker will not track the returned entities.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserTenant?> GetByUserIdAndTenantIdAsync(
        Guid userId,
        TenantId tenantId,
        bool asNoTracking = false,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a user-tenant association for the specified user and tenant with current unsaved changes.</summary>
    /// <param name="userId">The identifier of the user whose tenant association is to be retrieved.</param>
    /// <param name="tenantId">The identifier of the tenant whose user association is to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthUserTenant?> GetByUserIdAndTenantIdWithLocalChangesAsync(
        Guid userId,
        TenantId tenantId,
        CancellationToken cancellationToken = default);
}
