using Microsoft.Extensions.Logging;
using Gachnang.Core.Repositories;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityGuidRepository : Repository<TestDbContext, TestEntityGuid, Guid>,
    ITestEntityGuidRepository
{
    /// <inheritdoc />
    public TestEntityGuidRepository(TestDbContext dbContext, ILogger<TestEntityGuidRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    /// <inheritdoc />
    protected override DbSet<TestEntityGuid> GetDbSet()
    {
        return DbContext.TestEntityGuids;
    }
}