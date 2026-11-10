using Gachnang.Core.Pagination;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a pagination and filter request for <see cref="IShortUrl" />s.</summary>
public sealed class ShortUrlRequest : PagedRequest
{
    /// <summary>Gets or sets the fulltext to containing-filter over all text fields.</summary>
    public string? FullText { get; set; }

    /// <summary>Gets or sets the name to containing-filter the short URLs.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the shortened URL to containing-filter the short URLs.</summary>
    public string? ShortenedUrl { get; set; }

    /// <summary>Gets or sets the long URL to containing-filter the short URLs.</summary>
    public string? LongUrl { get; set; }
}