namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Represents a short URL.</summary>
public interface IShortUrl
{
    /// <summary>Gets or sets the human-readable name of the short URL.</summary>
    string Name { get; set; }

    /// <summary>Gets or sets the long URL.</summary>
    string LongUrl { get; set; }
}
