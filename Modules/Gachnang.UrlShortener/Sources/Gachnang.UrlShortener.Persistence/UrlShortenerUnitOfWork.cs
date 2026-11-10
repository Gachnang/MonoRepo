using Microsoft.Extensions.Logging;
using Gachnang.Core.Caching;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Gachnang.Core.UnitOfWorks;
using Gachnang.UrlShortener.Contexts;
using Gachnang.UrlShortener.Repositories;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener;

internal sealed class UrlShortenerUnitOfWork : UnitOfWork<UrlShortenerDbContext>, IUrlShortenerUnitOfWork
{
    private IShortUrlRepository? _shortUrls;

    /// <inheritdoc />
    public UrlShortenerUnitOfWork(
        UrlShortenerDbContext dbContext,
        IDatabaseFilters databaseFilters,
        IDatabaseTriggers databaseTriggers,
        ICacheTransaction cache,
        ILoggerFactory loggerFactory) : base(dbContext, databaseFilters, databaseTriggers, cache, loggerFactory)
    {
    }

    /// <inheritdoc />
    public IShortUrlRepository ShortUrls => _shortUrls ??= new ShortUrlRepository(
        DbContext,
        LoggerFactory.CreateLogger<ShortUrlRepository>());
}
