using Microsoft.Extensions.Logging;
using Gachnang.Core.Repositories;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityOwnedByTenantRepository : Repository<TestDbContext, TestEntityOwnedByTenant>,
    ITestEntityOwnedByTenantRepository
{
    /// <inheritdoc />
    public TestEntityOwnedByTenantRepository(
        TestDbContext dbContext,
        ILogger<TestEntityOwnedByTenantRepository>? logger = null) : base(dbContext, logger)
    {
    }
}