using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents public service that manages authentication rights.</summary>
[WithTags(nameof(AuthRights))]
public interface IAuthRightServicePublic
{
    /// <summary>The route group of the resource, shared by this contract and the private half that inherits it.</summary>
    const string GroupName = ApiConsts.ApiBaseRoute + "/auth/rights";

    /// <summary>Gets the rights of the current user.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/current-user-rights")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlySet<string>>]
    Task<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token value for the current user's rights.
    ///     <para>Used to determine if the user's rights have changed since the last retrieval.</para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/max-concurrency-token-current-user-rights")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<long>]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenCurrentUserRightsAsync(
        CancellationToken cancellationToken = default);
}
