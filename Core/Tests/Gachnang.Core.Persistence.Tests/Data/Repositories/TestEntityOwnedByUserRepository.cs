using Microsoft.Extensions.Logging;
using Gachnang.Core.Repositories;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityOwnedByUserRepository : Repository<TestDbContext, TestEntityOwnedByUser>,
    ITestEntityOwnedByUserRepository
{
    /// <inheritdoc />
    public TestEntityOwnedByUserRepository(
        TestDbContext dbContext,
        ILogger<TestEntityOwnedByUserRepository>? logger = null) : base(dbContext, logger)
    {
    }
}