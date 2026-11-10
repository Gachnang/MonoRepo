using Gachnang.Core.Api;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a private service for managing short URLs including create, update and delete operations.</summary>
public interface IShortUrlServicePrivate : IShortUrlServicePublic
{
    /// <summary>Gets a paged and filtered list of short URLs.</summary>
    /// <param name="request">The request to filter and page the short URLs.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<PagedResult<ShortUrlDto>>]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    Task<Result<PagedResult<ShortUrlDto>, Problem>> GetPagedListAsync(
        [Query] ShortUrlRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new short URL.</summary>
    /// <param name="shortUrlCreateDto">Contains the data required to create a new short URL.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}{GroupName}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ShortUrlDto>]
    [ProducesValidationProblem]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    Task<Result<ShortUrlDto, Problem>> CreateAsync(
        [Body] ShortUrlCreateDto shortUrlCreateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Updates existing short URL.</summary>
    /// <param name="shortUrlId">The identifier of the short URL to update.</param>
    /// <param name="shortUrlUpdateDto">Contains the data required to update existing short URL.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Post($"{ApiConsts.ApiBaseRouteV1}{GroupName}/{{shortUrlId}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ShortUrlDto>]
    [ProducesValidationProblem]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    Task<Result<ShortUrlDto, Problem>> UpdateAsync(
        ShortUrlId shortUrlId,
        [Body] ShortUrlUpdateDto shortUrlUpdateDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes existing short URL.</summary>
    /// <param name="shortUrlId">The identifier of the short URL to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Delete($"{ApiConsts.ApiBaseRouteV1}{GroupName}/{{shortUrlId}}")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ShortUrlDto>]
    [ProducesProblem(StatusCodes.Status401Unauthorized)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    Task<Result<ShortUrlDto, Problem>> DeleteAsync(
        ShortUrlId shortUrlId,
        CancellationToken cancellationToken = default);
}