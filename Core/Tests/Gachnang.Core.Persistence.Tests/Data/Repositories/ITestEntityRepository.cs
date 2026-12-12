using Gachnang.Core.Repositories;

namespace Gachnang.Core.Data.Repositories;

/// <summary>Represents a repository for <see cref="TestEntity" />.</summary>
public interface ITestEntityRepository : IPagedAndFilteredRepository<TestEntity, TestEntityRequest>,
    IHistoryRepository<TestEntity, TestEntityId>;
