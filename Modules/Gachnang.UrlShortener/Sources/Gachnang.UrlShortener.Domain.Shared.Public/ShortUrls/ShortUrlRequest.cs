using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Pagination;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a pagination and filter request for <see cref="IShortUrl" />s.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Query-model DTO bound by ASP.NET Core from the query string on the generated [AsParameters] endpoint: the binder writes the settable properties by reflection; ShortUrlRepository.ApplyFilter filters by Name, ShortenedUrl and LongUrl, the generated Refit stub reads the getters.")]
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
