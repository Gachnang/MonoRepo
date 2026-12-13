using Gachnang.Core.Api;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Auth.AuthRights;

/// <summary>Represents private service that manages authentication rights.</summary>
[WithTags(nameof(AuthRights))]
public interface IAuthRightServicePrivate : IAuthRightServicePublic
{
    /// <summary>Gets a paged list of auth rights matching the request.</summary>
    /// <param name="request">The filter and paging request.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<AuthRightDto>>]
    Task<Result<PagedResult<AuthRightDto>, Problem>> GetAuthRightsAsync(
        AuthRightRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Checks if an auth right with the given name exists, optionally excluding a specific id.</summary>
    /// <param name="rightName">The name of the right to check.</param>
    /// <param name="excludedRightId">The id of the right to exclude from the check (optional).</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/exists-right-with-name")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<bool>]
    Task<Result<bool, Problem>> ExistsAuthRightWithNameAsync(
        string rightName,
        AuthRightId? excludedRightId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing auth right by id.</summary>
    /// <param name="authRightId">The unique identifier of the right to update.</param>
    /// <param name="authRightUpdateDto">The data transfer object containing the information to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Put($"{GroupName}/{{authRightId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRightDto>]
    Task<Result<AuthRightDto, Problem>> UpdateAuthRightAsync(
        AuthRightId authRightId,
        [Body(BodySerializationMethod.Serialized)] AuthRightUpdateDto authRightUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new auth right.</summary>
    /// <param name="authRightCreateDto">The data transfer object containing the information of the right to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRightDto>(201)]
    Task<Result<AuthRightDto, Problem>> CreateAuthRightAsync(
        [Body] AuthRightCreateDto authRightCreateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes an auth right by id.</summary>
    /// <param name="authRightId">The unique identifier of the right to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{GroupName}/{{authRightId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRightDto>]
    Task<Result<AuthRightDto, Problem>> DeleteAuthRightAsync(
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a single auth right by its id.</summary>
    /// <param name="authRightId">The unique identifier of the right to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/{{authRightId:Guid}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRightDto>]
    Task<Result<AuthRightDto, Problem>> GetAuthRightByIdAsync(
        AuthRightId authRightId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the history of an auth right by id.</summary>
    /// <param name="authRightId">The unique identifier of the right to retrieve its history.</param>
    /// <param name="request">The request to get the paginated history of the entity.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/{{authRightId:Guid}}/history")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<IHistoryEntry<AuthRightId>>>]
    Task<Result<PagedResult<IHistoryEntry<AuthRightId>>, Problem>> GetAuthRightHistoryAsync(
        AuthRightId authRightId,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a single auth right by its <see cref="AuthRightDto.RightName" />.</summary>
    /// <param name="rightName">The name of the right to be retrieved.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/by-name/{{rightName}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<AuthRightDto>]
    Task<Result<AuthRightDto, Problem>> GetAuthRightByNameAsync(
        string rightName,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the maximum concurrency token over all auth rights.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{GroupName}/max-concurrency-token")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<long>]
    Task<Result<long?, Problem>> GetMaxConcurrencyTokenRightsAsync(CancellationToken cancellationToken = default);
}
