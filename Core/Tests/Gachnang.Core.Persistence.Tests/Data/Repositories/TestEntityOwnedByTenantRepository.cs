using Gachnang.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityOwnedByTenantRepository : Repository<TestDbContext, TestEntityOwnedByTenant>,
    ITestEntityOwnedByTenantRepository
{
    public TestEntityOwnedByTenantRepository(
        TestDbContext dbContext,
        ILogger<TestEntityOwnedByTenantRepository>? logger = null) : base(dbContext, logger) { }
}
