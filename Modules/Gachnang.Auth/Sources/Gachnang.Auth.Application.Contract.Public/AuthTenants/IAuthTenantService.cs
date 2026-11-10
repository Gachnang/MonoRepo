using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Represents service that manages tenants.</summary>
public interface IAuthTenantService
{
    /// <summary>Gets the current tenant.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<Result<AuthTenantDto, Problem>> GetCurrentTenantAsync(CancellationToken cancellationToken = default);
}