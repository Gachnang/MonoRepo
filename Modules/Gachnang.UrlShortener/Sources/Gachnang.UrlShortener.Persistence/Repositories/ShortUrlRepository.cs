using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;
using Gachnang.Core.Types;
using Gachnang.UrlShortener.Contexts;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener.Repositories;

internal sealed class ShortUrlRepository : Repository<UrlShortenerDbContext, ShortUrl, ShortUrlId>, IShortUrlRepository
{
    /// <inheritdoc />
    public ShortUrlRepository(UrlShortenerDbContext dbContext, ILogger<ShortUrlRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public Task<PagedResult<IHistoryEntry<ShortUrlId>>> GetHistoriesByIdAsync(
        ShortUrlId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesByIdAsync<ShortUrl, ShortUrlId>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PagedResult<IHistoryEntry<ShortUrlId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesAsync<ShortUrl, ShortUrlId>(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<ShortUrl>> GetPagedListAsync(
        ShortUrlRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        long count = await ApplyFilter(GetQueryable(), request).LongCountAsync(cancellationToken);
        List<ShortUrl> entries =
            await ApplyOrder(
                    ApplyFilter(GetQueryable(), request),
                    string.IsNullOrEmpty(request?.SortOrder) ? (OrderString?)null : new OrderString(request.SortOrder))
                .PageBy(request?.Skip ?? PagedRequest.SkipDefault, request?.Take ?? PagedRequest.TakeDefault)
                .ToListAsync(cancellationToken);

        return new() { Data = entries, TotalCount = count };
    }

    /// <inheritdoc />
    public Task<ShortUrl?> GetByShortenedUrlAsync(string shortenedUrl, CancellationToken cancellationToken = default)
    {
        return GetQueryable().FirstOrDefaultAsync(x => x.ShortenedUrl == shortenedUrl, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long?> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
    {
        using (DbContext.DatabaseFilters.SoftDelete.Disable())
        {
            return await GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
        }
    }

    /// <summary>Filters a collection of <see cref="ShortUrl" />s based on a <see cref="ShortUrlRequest" />.</summary>
    /// <param name="query">The queryable to be filtered based on the request criteria.</param>
    /// <param name="request">Contains the criteria used to filter the queryable.</param>
    private static IQueryable<ShortUrl> ApplyFilter(IQueryable<ShortUrl> query, ShortUrlRequest? request)
    {
        return query
            .WhereIf(!string.IsNullOrWhiteSpace(request?.Name), x => x.Name.Contains(request!.Name!))
            .WhereIf(
                !string.IsNullOrWhiteSpace(request?.ShortenedUrl),
                x => x.ShortenedUrl.Contains(request!.ShortenedUrl!))
            .WhereIf(!string.IsNullOrWhiteSpace(request!.LongUrl), x => x.LongUrl.Contains(request.LongUrl!));
    }

    /// <inheritdoc />
    protected override IQueryable<ShortUrl> ApplyOrder(IQueryable<ShortUrl> query, OrderString? sortOrder = null)
    {
        query = query.OrderBy(sortOrder, out bool isOrdered);
        if (!isOrdered)
        {
            // Default ordering by creation time if no specific order is provided
            query = query.OrderByDescending(x => x.CreationTime);
        }

        return query;
    }

    /// <inheritdoc />
    protected override DbSet<ShortUrl> GetDbSet()
    {
        return DbContext.ShortUrls;
    }
}