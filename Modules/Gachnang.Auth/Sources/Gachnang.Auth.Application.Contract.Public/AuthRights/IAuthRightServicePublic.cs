using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents public service that manages authentication rights.</summary>
public interface IAuthRightServicePublic
{
    /// <summary>Gets the rights of the current user.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPublic.Rights.GetCurrentUsersRights}")]
    Task<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token value for the current user's rights.
    ///     <para>Used to determine if the user's rights have changed since the last retrieval.</para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get(
        $"{ApiConsts.ApiBaseRouteV1}/{AuthRoutesPublic.Rights.Group}/{AuthRoutesPublic.Rights.GetMaxConcurrencyTokenCurrentUsersRights}")]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenCurrentUserRightsAsync(
        CancellationToken cancellationToken = default);
}