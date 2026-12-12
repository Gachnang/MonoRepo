using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Logger;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of triggers for entity key inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForEntityKeyTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForEntityKeyTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForEntityKeyTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForEntityKeyTests)),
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

    /// <summary>Saved entities should have a set id when empty.</summary>
    [Fact(DisplayName = "Trigger_ShouldSetKeyId_WhenEmpty_StronglyTyped")]
    public async Task Trigger_ShouldSetKeyId_WhenEmpty_StronglyTyped_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntity entity = new() { Value = "EmptyKey" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.NotEqual(TestEntityId.Empty, entity.Id);
        Assert.NotEqual(Guid.Empty, entity.Id.Value);
        Assert.Empty(logs);
    }

    /// <summary>Saved entities should have a set id when empty.</summary>
    [Fact(DisplayName = "Trigger_ShouldSetKeyId_WhenEmpty_Guid")]
    public async Task Trigger_ShouldSetKeyId_WhenEmpty_Guid_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntityGuid entity = new() { Value = "EmptyKey" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityGuidRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Empty(logs);
    }

    /// <summary>Saved entities should not have changed id when not empty.</summary>
    [Fact(DisplayName = "Trigger_ShouldNotSetKeyId_WhenNotEmpty_StronglyTyped")]
    public async Task Trigger_ShouldNotSetKeyId_WhenNotEmpty_StronglyTyped_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntityId testEntityId = TestEntityId.New();
        TestEntity entity = new() { Id = testEntityId, Value = "EmptyKey" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.NotEqual(TestEntityId.Empty, entity.Id);
        Assert.NotEqual(Guid.Empty, entity.Id.Value);
        Assert.Equal(testEntityId, entity.Id);
        Assert.Equal(testEntityId.Value, entity.Id.Value);
        Assert.Empty(logs);
    }

    /// <summary>Saved entities should not have changed id when not empty.</summary>
    [Fact(DisplayName = "Trigger_ShouldNotSetKeyId_WhenNotEmpty_Guid")]
    public async Task Trigger_ShouldNotSetKeyId_WhenNotEmpty_Guid_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        Guid testEntityId = Guid.NewGuid();
        TestEntityGuid entity = new() { Id = testEntityId, Value = "EmptyKey" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityGuidRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(testEntityId, entity.Id);
        Assert.Empty(logs);
    }
}
