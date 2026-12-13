using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Logger;
using Gachnang.Core.Problems;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of concurrency token trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasConcurrencyTokenTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasConcurrencyTokenTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasConcurrencyTokenTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasConcurrencyTokenTests)),
            sc => sc.AddFakeLogger(
                minLogLevelPerCategory: new(StringComparer.Ordinal)
                {
                    { typeof(TestEntityRepository).FullName!, LogLevel.Debug },
                    { typeof(TestUnitOfWork).FullName!, LogLevel.Debug },
                }));
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Trigger should be enabled by default and saved entities should have a changed concurrency token.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetConcurrencyToken")]
    public async Task Trigger_OnEnabled_ShouldHaveSetConcurrencyToken_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntityId testEntityId = TestEntityId.New();
        TestEntity entity = new() { Id = testEntityId, Value = "ConcurrencyToken" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.NotEqual(0, entity.ConcurrencyToken);
        Assert.Empty(logs);
    }

    /// <summary>Trigger should be enabled by default and throw when concurrency token is set and differs.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldThrowWhenSetConcurrencyTokenDiffer")]
    public async Task Trigger_OnEnabled_ShouldThrowWhenSetConcurrencyTokenDiffer_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntityId testEntityId = TestEntityId.New();
        TestEntity entity = new() { Id = testEntityId, Value = "ConcurrencyToken" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        await Assert.ThrowsAsync<ProblemException>(async () =>
        {
            await using AsyncServiceScope localScope = _serviceProvider.CreateAsyncScope();
            TestUnitOfWork localUow = localScope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

            TestEntity? entityUpdated = await localUow.TestEntityRepository.GetByIdAsync(testEntityId);

            Assert.NotNull(entityUpdated);

            await using (await localUow.BeginAsync())
            {
                entityUpdated.ConcurrencyToken = 666;

                await localUow.TestEntityRepository.UpdateAsync(entityUpdated);
                await localUow.CommitAsync();
            }
        });

        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();
        Assert.Empty(logs);
    }
}
