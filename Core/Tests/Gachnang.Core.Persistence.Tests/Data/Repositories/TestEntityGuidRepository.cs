using Gachnang.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Data.Repositories;

internal sealed class TestEntityGuidRepository : Repository<TestDbContext, TestEntityGuid, Guid>,
    ITestEntityGuidRepository
{
    public TestEntityGuidRepository(TestDbContext dbContext, ILogger<TestEntityGuidRepository>? logger = null) : base(
        dbContext,
        logger) { }

    /// <inheritdoc />
    protected override DbSet<TestEntityGuid> GetDbSet()
    {
        return DbContext.TestEntityGuids;
    }
}
