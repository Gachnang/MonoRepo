using Gachnang.Core.UnitOfWorks;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener;

/// <summary>Represents the unit of work for the UrlShortener module.</summary>
public interface IUrlShortenerUnitOfWork : IUnitOfWork
{
    /// <summary>Gets the repository for <see cref="ShortUrl" />s.</summary>
    IShortUrlRepository ShortUrls { get; }
}
