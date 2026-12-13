using Gachnang.Core.Repositories;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a repository for <see cref="ShortUrl" /> entities.</summary>
public interface IShortUrlRepository : IHistoryRepository<ShortUrl, ShortUrlId>,
    IPagedAndFilteredRepository<ShortUrl, ShortUrlRequest>,
    IConcurrencyTokenRepository<ShortUrl>
{
    /// <summary>Gets a single <see cref="ShortUrl" /> by its <see cref="ShortUrl.ShortenedUrl" />.</summary>
    /// <param name="shortenedUrl">The shortened URL to search for.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<ShortUrl?> GetByShortenedUrlAsync(string shortenedUrl, CancellationToken cancellationToken = default);
}
