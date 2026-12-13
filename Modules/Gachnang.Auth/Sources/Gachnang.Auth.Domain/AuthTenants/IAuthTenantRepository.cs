using Gachnang.Core.Repositories;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Represents a repository for managing <see cref="AuthTenant" /> entities.</summary>
public interface IAuthTenantRepository : IHistoryRepository<AuthTenant, TenantId>,
    IPagedAndFilteredRepository<AuthTenant, AuthTenantRequest>,
    IConcurrencyTokenRepository<AuthTenant>
{
    /// <summary>Gets a tenant by its name.</summary>
    /// <remarks>
    ///     This method performs a case-insensitive search for the tenant name. If no matching tenant is found, the method
    ///     returns <see langword="null" />.
    /// </remarks>
    /// <param name="normalizedTenantName">
    ///     The normalized name of the tenant to retrieve.
    ///     <para>Use <see cref="Microsoft.AspNetCore.Identity.ILookupNormalizer" /> to normalize.</para>
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<AuthTenant?> GetByTenantNameAsync(string normalizedTenantName, CancellationToken cancellationToken = default);
}
