namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a short URL with all its properties.</summary>
public interface IShortUrlFull : IShortUrl
{
    /// <summary>Gets the shortened URL.</summary>
    string ShortenedUrl { get; }
}
