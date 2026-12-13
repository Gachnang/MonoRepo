namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Defines a data transfer object for creating a short URL.</summary>
public class ShortUrlCreateDto : IShortUrl
{
    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public string LongUrl { get; set; } = string.Empty;
}
