using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Logger;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of creation time trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasCreationTimeTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private FakeTimeProvider _fakeTimeProvider = null!;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasCreationTimeTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasCreationTimeTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _fakeTimeProvider = new();
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasCreationTimeTests)),
            sc => sc
                .AddSingleton<TimeProvider>(_fakeTimeProvider)
                .AddFakeLogger(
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

    /// <summary>Trigger should be enabled by default and saved entities should have a set creation time when it is default.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetCreationTimeWhenDefault")]
    public async Task Trigger_OnEnabled_ShouldHaveSetCreationTimeWhenDefault_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        DateTimeOffset fakedTime = new(
            2022,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.FromHours(1));
        _fakeTimeProvider.SetUtcNow(fakedTime);

        // Act
        TestEntity entity = new() { Value = "Created" };
        DateTimeOffset beforeSave = entity.CreationTime;
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.Equal(default(DateTimeOffset), beforeSave);
        Assert.NotEqual(beforeSave, entity.CreationTime);
        Assert.Equal(fakedTime, entity.CreationTime);
        Assert.Empty(logs);
    }

    /// <summary>
    ///     Trigger should be enabled by default and saved entities should not have a set creation time when it is not
    ///     default.
    /// </summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldNotHaveSetCreationTimeWhenNotDefault")]
    public async Task Trigger_OnEnabled_ShouldNotHaveSetCreationTimeWhenNotDefault_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        DateTimeOffset fakedTime = new(
            2022,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.FromHours(1));
        DateTimeOffset definedTime = new(
            2021,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.FromHours(1));
        _fakeTimeProvider.SetUtcNow(fakedTime);

        // Act
        TestEntity entity = new() { Value = "Created", CreationTime = definedTime };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.NotEqual(fakedTime, entity.CreationTime);
        Assert.Equal(definedTime, entity.CreationTime);
        Assert.Empty(logs);
    }

    /// <summary>When Trigger is disabled, saved entities should not have a set creation time.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotHaveSetCreationTime")]
    public async Task Trigger_OnDisabled_ShouldNotHaveSetCreationTime_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        DateTimeOffset fakedTime = new(
            2022,
            1,
            1,
            0,
            0,
            0,
            TimeSpan.FromHours(1));
        _fakeTimeProvider.SetUtcNow(fakedTime);

        // Act
        TestEntity entity = new() { Value = "Created" };
        DateTimeOffset beforeSave = entity.CreationTime;
        await using (await unitOfWork.BeginAsync())
        {
            using (unitOfWork.DatabaseTriggers.HasCreationTime.Disable())
            {
                await unitOfWork.TestEntityRepository.AddAsync(entity);
                await unitOfWork.CommitAsync();
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.Equal(default(DateTimeOffset), beforeSave);
        Assert.Equal(beforeSave, entity.CreationTime);
        Assert.NotEqual(fakedTime, entity.CreationTime);
        Assert.Empty(logs);
    }
}
