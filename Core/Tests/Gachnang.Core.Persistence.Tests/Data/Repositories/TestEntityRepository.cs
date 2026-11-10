using Microsoft.Extensions.Logging;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityRepository : Repository<TestDbContext, TestEntity, TestEntityId>, ITestEntityRepository
{
    /// <summary>Compiled query for filtering and counting <see cref="TestEntity" />s.</summary>
    private static readonly Func<TestDbContext, TestEntityRequest?, Task<int>> FilteredQueryCount =
        EF.CompileAsyncQuery((TestDbContext context, TestEntityRequest? request) =>
            ApplyFilter(GetQueryable(context, true), request).Count());

    /// <summary>Compiled query for filtering and paging <see cref="TestEntity" />s.</summary>
    private static readonly Func<TestDbContext, TestEntityRequest?, int, int, bool, IAsyncEnumerable<TestEntity>>
        FilteredQueryValues =
            EF.CompileAsyncQuery((TestDbContext context, TestEntityRequest? request, int skip, int take,
                bool asNoTracking) => ApplyFilter(GetQueryable(context, asNoTracking), request).PageBy(skip, take));

    /// <inheritdoc />
    public TestEntityRepository(TestDbContext dbContext, ILogger<TestEntityRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    public async Task<PagedResult<TestEntity>> GetPagedListAsync(
        TestEntityRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        int count = await FilteredQueryCount(DbContext, request);
        List<TestEntity> entries = await FilteredQueryValues(
                DbContext,
                request,
                request?.Skip ?? PagedRequest.SkipDefault,
                request?.Take ?? PagedRequest.TakeDefault,
                true)
            .ToListAsync(cancellationToken);

        return new() { Data = entries, TotalCount = count };
    }

    /// <inheritdoc />
    public Task<PagedResult<IHistoryEntry<TestEntityId>>> GetHistoriesByIdAsync(
        TestEntityId id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesByIdAsync<TestEntity, TestEntityId>(id, request, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PagedResult<IHistoryEntry<TestEntityId>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return DbContext.GetHistoriesAsync<TestEntity, TestEntityId>(request, cancellationToken);
    }

    /// <summary>Filters a collection of <see cref="TestEntity" />s based on a <see cref="TestEntityRequest" />.</summary>
    /// <param name="query">The queryable to be filtered based on the request criteria.</param>
    /// <param name="request">Contains the criteria used to filter the queryable.</param>
    private static IQueryable<TestEntity> ApplyFilter(IQueryable<TestEntity> query, TestEntityRequest? request)
    {
        return query.WhereIf(!string.IsNullOrWhiteSpace(request?.Value), e => e.Value.Contains(request!.Value!));
    }

    /// <inheritdoc />
    protected override DbSet<TestEntity> GetDbSet()
    {
        return GetDbSet(DbContext);
    }

    private static DbSet<TestEntity> GetDbSet(TestDbContext dbContext)
    {
        return dbContext.TestEntities;
    }

    private static IQueryable<TestEntity> GetQueryable(TestDbContext dbContext, bool asNoTracking = false)
    {
        DbSet<TestEntity> dbSet = GetDbSet(dbContext);
        return asNoTracking ? dbSet.AsNoTracking() : dbSet;
    }
}