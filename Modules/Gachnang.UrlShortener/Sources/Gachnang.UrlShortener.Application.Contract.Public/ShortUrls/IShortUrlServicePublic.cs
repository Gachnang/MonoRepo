using Gachnang.Core.Api;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a public service for reading short URLs.</summary>
public interface IShortUrlServicePublic
{
    /// <summary>Gets the name of the group to which the short URL service belongs.</summary>
    const string GroupName = "/shortener/short-urls";

    /// <summary>Retrieves a short URL based on its unique identifier.</summary>
    /// <param name="shortUrlId">The unique identifier for the short URL being requested.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}{GroupName}/{{shortUrlId}}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ShortUrlDto>]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    Task<Result<ShortUrlDto, Problem>> GetByIdAsync(
        ShortUrlId shortUrlId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a single read representation of a short URL by its shortened URL alias.</summary>
    /// <param name="shortenedUrl">The shortened URL to search for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}{GroupName}/by-shortened-url/{{shortenedUrl}}")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ShortUrlDto>]
    [ProducesProblem(StatusCodes.Status404NotFound)]
    Task<Result<ShortUrlDto, Problem>> GetByShortenedUrlAsync(
        [Query] string shortenedUrl,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Gets the maximum concurrency token value.
    ///     <para>
    ///         The concurrency token will be the last time (Ticks of UTC to not get influenced by timezone) this entity was
    ///         created or updated so it can be used to detect changes.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    [Get($"{ApiConsts.ApiBaseRouteV1}{GroupName}/max-concurrency-token")]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default);
}