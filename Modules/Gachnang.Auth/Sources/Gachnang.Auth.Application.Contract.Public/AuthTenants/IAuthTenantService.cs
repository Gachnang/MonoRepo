using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthTenants;

/// <summary>Represents service that manages tenants.</summary>
[WithTags(nameof(AuthTenants))]
public interface IAuthTenantService
{
    /// <summary>The route group of the resource, shared by this contract and the private half that inherits it.</summary>
    const string GroupName = ApiConsts.ApiBaseRoute + "/auth/tenants";

    /// <summary>Gets the current tenant.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/current")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthTenantDto>]
    Task<Result<AuthTenantDto, Problem>> GetCurrentTenantAsync(CancellationToken cancellationToken = default);
}
