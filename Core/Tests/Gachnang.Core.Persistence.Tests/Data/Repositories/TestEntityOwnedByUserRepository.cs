using Gachnang.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityOwnedByUserRepository : Repository<TestDbContext, TestEntityOwnedByUser>,
    ITestEntityOwnedByUserRepository
{
    public TestEntityOwnedByUserRepository(
        TestDbContext dbContext,
        ILogger<TestEntityOwnedByUserRepository>? logger = null) : base(dbContext, logger) { }
}
