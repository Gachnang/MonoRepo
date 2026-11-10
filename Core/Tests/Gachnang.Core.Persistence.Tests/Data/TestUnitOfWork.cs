using Microsoft.Extensions.Logging;
using Gachnang.Core.Caching;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Gachnang.Core.UnitOfWorks;

namespace Gachnang.Core.Data;

internal sealed class TestUnitOfWork : UnitOfWork<TestDbContext>
{
    private TestEntityRepository? _testEntities;
    private TestEntityOwnedByTenantRepository? _testEntitiesOwnedByTenant;
    private TestEntityGuidRepository? _testEntityGuids;
    private TestEntityOwnedByUserRepository? _testEntityOwnedByUserRepository;

    /// <inheritdoc />
    public TestUnitOfWork(
        TestDbContext dbContext,
        IDatabaseFilters databaseFilters,
        IDatabaseTriggers databaseTriggers,
        ICacheTransaction cache,
        ILoggerFactory loggerFactory)
        : base(dbContext, databaseFilters, databaseTriggers, cache, loggerFactory)
    {
    }

    /// <summary>Gets the <see cref="ITestEntityRepository" />.</summary>
    public ITestEntityRepository TestEntityRepository => _testEntities ??= new(
        DbContext,
        LoggerFactory.CreateLogger<TestEntityRepository>());

    /// <summary>Gets the <see cref="ITestEntityGuidRepository" />.</summary>
    public ITestEntityGuidRepository TestEntityGuidRepository => _testEntityGuids ??= new(
        DbContext,
        LoggerFactory.CreateLogger<TestEntityGuidRepository>());

    /// <summary>Gets the <see cref="ITestEntityOwnedByTenantRepository" />.</summary>
    public ITestEntityOwnedByTenantRepository TestEntityOwnedByTenantRepository => _testEntitiesOwnedByTenant ??=
        new(DbContext, LoggerFactory.CreateLogger<TestEntityOwnedByTenantRepository>());

    /// <summary>Gets the <see cref="ITestEntityOwnedByUserRepository" />.</summary>
    public ITestEntityOwnedByUserRepository TestEntityOwnedByUserRepository => _testEntityOwnedByUserRepository ??=
        new(DbContext, LoggerFactory.CreateLogger<TestEntityOwnedByUserRepository>());
}
