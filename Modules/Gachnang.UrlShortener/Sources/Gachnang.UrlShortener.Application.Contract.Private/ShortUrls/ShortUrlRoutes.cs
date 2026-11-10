using Gachnang.Core.Api;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Defines the routes for <see cref="IShortUrlServicePrivate" />.</summary>
public static class ShortUrlRoutes
{
    /// <summary>The base path for the API related to short URLs.</summary>
    public static readonly string BasePath = $"{UrlShortenerRoutes.BasePath}/short-urls";

    /// <summary>Redirect route for shortened URLs.</summary>
    public static readonly RouteString Redirect = new("", "/s/{shortenedUrl}");

    /// <summary>The path for the API related to short URLs with an id.</summary>
    public static readonly RouteString ById = new(BasePath, "{shortUrlId:long}");
}