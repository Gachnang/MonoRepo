using StronglyTypedIds;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Defines the identification of a <see cref="IShortUrl" />.</summary>
[StronglyTypedId(Template.Long)]
public readonly partial struct ShortUrlId;
