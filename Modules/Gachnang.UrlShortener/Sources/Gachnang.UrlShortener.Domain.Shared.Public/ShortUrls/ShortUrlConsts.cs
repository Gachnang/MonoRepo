namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Contains constants related to short URLs.</summary>
public static class ShortUrlConsts
{
    /// <summary>Defines the maximum allowed length for <see cref="IShortUrl.Name" />.</summary>
    public const int MaxNameLength = 128;

    /// <summary>Defines the minimum allowed length for <see cref="IShortUrl.Name" />.</summary>
    public const int MinNameLength = 3;

    /// <summary>Defines the maximum allowed length for <see cref="IShortUrl.LongUrl" />.</summary>
    public const int MaxLongUrlLength = 2048;
}
