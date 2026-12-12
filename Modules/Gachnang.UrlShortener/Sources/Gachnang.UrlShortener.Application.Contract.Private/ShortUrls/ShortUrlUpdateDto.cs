using Gachnang.Core.Entities;

namespace Gachnang.UrlShortener.ShortUrls;

/// <summary>Defines a data transfer object for updating a short URL.</summary>
public class ShortUrlUpdateDto : ShortUrlCreateDto, IHasConcurrencyToken
{
    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }
}
