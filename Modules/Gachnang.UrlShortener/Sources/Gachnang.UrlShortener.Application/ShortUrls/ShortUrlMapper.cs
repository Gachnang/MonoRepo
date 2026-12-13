using Riok.Mapperly.Abstractions;

namespace Gachnang.UrlShortener.ShortUrls;

[Mapper]
internal static partial class ShortUrlMapper
{
    public static partial ShortUrlDto ToDto(ShortUrl shortUrl);

    [MapperIgnoreTarget(nameof(ShortUrl.Id))]
    [MapperIgnoreTarget(nameof(ShortUrl.ConcurrencyToken))]
    [MapperIgnoreTarget(nameof(ShortUrl.ShortenedUrl))]
    [MapperIgnoreTarget(nameof(ShortUrl.CreationTime))]
    [MapperIgnoreTarget(nameof(ShortUrl.CreatorId))]
    [MapperIgnoreTarget(nameof(ShortUrl.LastModificationTime))]
    [MapperIgnoreTarget(nameof(ShortUrl.LastModifierId))]
    [MapperIgnoreTarget(nameof(ShortUrl.DeletionTime))]
    [MapperIgnoreTarget(nameof(ShortUrl.DeleterId))]
    [MapperIgnoreTarget(nameof(ShortUrl.IsDeleted))]
    public static partial ShortUrl ToEntity(ShortUrlCreateDto shortUrlCreateDto);

    [MapperIgnoreTarget(nameof(ShortUrl.Id))]
    [MapperIgnoreTarget(nameof(ShortUrl.CreationTime))]
    [MapperIgnoreTarget(nameof(ShortUrl.CreatorId))]
    [MapperIgnoreTarget(nameof(ShortUrl.LastModificationTime))]
    [MapperIgnoreTarget(nameof(ShortUrl.LastModifierId))]
    [MapperIgnoreTarget(nameof(ShortUrl.DeletionTime))]
    [MapperIgnoreTarget(nameof(ShortUrl.DeleterId))]
    [MapperIgnoreTarget(nameof(ShortUrl.IsDeleted))]
    [MapperIgnoreTarget(nameof(ShortUrl.ShortenedUrl))]
    public static partial void ApplyOnEntity(ShortUrlUpdateDto shortUrlUpdateDto, ShortUrl shortUrl);
}
