using Gachnang.UrlShortener.Helpers;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener.Unit;

/// <summary>
///     Guards the placeholder written on insert by <see cref="ShortUrlService" />: it must stay resolvable to nothing
///     and stay out of the real base62 code space, so overlapping creates cannot collide on the unique index.
/// </summary>
public class ShortUrlPlaceholderTests
{
    /// <summary>
    ///     Tests the reserved placeholder written on insert by <see cref="ShortUrlService" />: it stays resolvable to
    ///     nothing and stays out of the real base62 code space, so overlapping creates cannot collide on the unique
    ///     index.
    /// </summary>
    [Fact(DisplayName = "Reserved placeholder is within the column length and never decodes to a short url")]
    public void CreateReservedPlaceholder_WhenGenerated_ShouldStayUnresolvable()
    {
        string placeholder = ShortUrlService.CreateReservedPlaceholder();

        Assert.Equal(12, placeholder.Length);
        Assert.Throws<FormatException>(() => Base62.DecodeBase62ToNumber<long>(placeholder));
    }
}