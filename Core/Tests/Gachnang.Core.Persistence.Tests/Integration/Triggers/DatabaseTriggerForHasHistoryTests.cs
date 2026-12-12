using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Entities;
using Gachnang.Core.Extensions;
using Gachnang.Core.Logger;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of history trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasHistoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasHistoryTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasHistoryTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasHistoryTests)),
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

    /// <summary>Trigger should be enabled by default and create an empty (PreviousValues null) history entry on create.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldCreateEmptyHistoryEntryOnCreate")]
    public async Task Trigger_OnEnabled_ShouldCreateEmptyHistoryEntryOnCreate_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntity newEntity = new() { Id = TestEntityId.New(), Value = "Created" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(newEntity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        PagedResult<IHistoryEntry<TestEntityId>> history
            = await unitOfWork.TestEntityRepository.GetHistoriesByIdAsync(newEntity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.Single(history.Data);
        Assert.Equal(newEntity.Id, history.Data[0].EntityId);
        Assert.Null(history.Data[0].PreviousValues);
        Assert.Empty(logs);
    }

    /// <summary>Trigger should be enabled by default and create an empty (PreviousValues null) history entry on bulk create.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldCreateEmptyHistoryEntryOnCreateMultiple")]
    public async Task Trigger_OnEnabled_ShouldCreateEmptyHistoryEntryOnCreateMultiple_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        IReadOnlyList<TestEntity> newEntities = Enumerable
            .Range(0, 10)
            .Select(i => new TestEntity { Value = $"Created_{i.ToString(CultureInfo.InvariantCulture)}" })
            .ToList();

        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddRangeAsync(newEntities);
            await unitOfWork.CommitAsync();
        }

        // Assert
        PagedResult<IHistoryEntry<TestEntityId>> histories = await unitOfWork.TestEntityRepository.GetHistoriesAsync();
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        List<IHistoryEntry<TestEntityId>> data
            = histories.Data.Where(e => newEntities.Select(x => x.Id).Contains(e.EntityId)).ToList();
        Assert.Equal(10, data.Count);
        foreach (IHistoryEntry<TestEntityId> history in data)
        {
            Assert.Null(history.PreviousValues);
        }

        Assert.Empty(logs);
    }

    /// <summary>Trigger should be enabled by default and create a history entry on update with filled previousValues.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldCreateHistoryEntryOnChange")]
    public async Task Trigger_OnEnabled_ShouldCreateHistoryEntryOnChange_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        TestEntity newEntity = new() { Id = TestEntityId.New(), Value = "Created" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(newEntity);
            await unitOfWork.CommitAsync();
        }

        long concurrencyToken = newEntity.ConcurrencyToken;

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            newEntity.Value = "Modified";
            await unitOfWork.TestEntityRepository.UpdateAsync(newEntity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        PagedResult<IHistoryEntry<TestEntityId>> history
            = await unitOfWork.TestEntityRepository.GetHistoriesByIdAsync(newEntity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.True(newEntity.ConcurrencyToken > concurrencyToken);
        Assert.Equal(2, history.Data.Count);
        Assert.Equal(newEntity.Id, history.Data[1].EntityId);
        Assert.Null(history.Data[1].PreviousValues);
        Assert.Equal(newEntity.Id, history.Data[0].EntityId);
        Assert.NotNull(history.Data[0].PreviousValues);

        JsonDocument previousValues = JsonDocument.Parse(history.Data[0].PreviousValues!);

        Assert.Equal("Created", previousValues.RootElement.GetProperty(nameof(TestEntity.Value)).GetString());
        Assert.Equal(
            concurrencyToken,
            previousValues.RootElement.GetProperty(nameof(TestEntity.ConcurrencyToken)).GetInt64());
        Assert.Equal(
            JsonValueKind.Null,
            previousValues.RootElement.GetProperty(nameof(TestEntity.LastModificationTime)).ValueKind);

        Assert.False(previousValues.RootElement.TryGetProperty(nameof(TestEntity.Id), out _));
        Assert.False(previousValues.RootElement.TryGetProperty(nameof(TestEntity.IsDeleted), out _));
        Assert.False(previousValues.RootElement.TryGetProperty(nameof(TestEntity.DeletionTime), out _));
        Assert.False(previousValues.RootElement.TryGetProperty(nameof(TestEntity.CreationTime), out _));

        Assert.Empty(logs);
    }

    private static ActivitySamplingResult SampleActivity<T>(ref ActivityCreationOptions<T> options)
    {
        return ActivitySamplingResult.AllDataAndRecorded;
    }

    /// <summary>History entry should have infos of activities when an entity is created and updated in a database context.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldApplyActivity")]
    public async Task Trigger_OnEnabled_ShouldApplyActivity_Async()
    {
        const string activitySourceName = nameof(Trigger_OnEnabled_ShouldApplyActivity_Async);
        const string activityCreate = nameof(activityCreate);
        const string activityUpdate = nameof(activityUpdate);

        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        using ActivityListener activityListener = new();
        activityListener.ShouldListenTo = activitySource =>
            activitySource.Name.Equals(activitySourceName, StringComparison.Ordinal);
        activityListener.ActivityStarted = activity =>
            Console.WriteLine("ActivityStarted " + activity.OperationName + " " + activity.Id);
        activityListener.ActivityStopped = activity =>
            Console.WriteLine("ActivityStopped " + activity.OperationName + " " + activity.Id);
        activityListener.Sample = SampleActivity;

        ActivitySource.AddActivityListener(activityListener);
        using ActivitySource source = new(activitySourceName);

        // Act
        using Activity createActivity = source.StartActivity(activityCreate)!;

        TestEntity newEntity = new() { Id = TestEntityId.New(), Value = "Created" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(newEntity);
            await unitOfWork.CommitAsync();
        }

        using Activity updateActivity = source.StartActivity(activityUpdate)!;

        await using (await unitOfWork.BeginAsync())
        {
            newEntity.Value = "Modified";
            await unitOfWork.TestEntityRepository.UpdateAsync(newEntity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        PagedResult<IHistoryEntry<TestEntityId>> history
            = await unitOfWork.TestEntityRepository.GetHistoriesByIdAsync(newEntity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.Equal(2, history.Data.Count);
        Assert.Equal(createActivity.TraceId.ToString(), history.Data[1].TraceId);
        Assert.Equal(createActivity.SpanId.ToString(), history.Data[1].SpanId);
        Assert.Null(history.Data[1].ParentId);
        Assert.Equal(updateActivity.TraceId.ToString(), history.Data[0].TraceId);
        Assert.Equal(updateActivity.SpanId.ToString(), history.Data[0].SpanId);
        Assert.Equal(createActivity.Id, history.Data[0].ParentId);
        Assert.Empty(logs);
    }

    /// <summary>When Trigger is disabled, should not create an empty (PreviousValues null) history entry on create.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotCreateEmptyHistoryEntryOnCreate")]
    public async Task Trigger_OnDisabled_ShouldNotCreateEmptyHistoryEntryOnCreate_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntity newEntity = new() { Id = TestEntityId.New(), Value = "Created" };
        await using (await unitOfWork.BeginAsync())
        {
            using (unitOfWork.DatabaseTriggers.HasHistory.Disable())
            {
                await unitOfWork.TestEntityRepository.AddAsync(newEntity);
                await unitOfWork.CommitAsync();
            }
        }

        // Assert
        PagedResult<IHistoryEntry<TestEntityId>> history
            = await unitOfWork.TestEntityRepository.GetHistoriesByIdAsync(newEntity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.Empty(history.Data);
        Assert.Empty(logs);
    }

    /// <summary>When Trigger is disabled, should not create a history entry on update.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotCreateHistoryEntryOnChange")]
    public async Task Trigger_OnDisabled_ShouldNotCreateHistoryEntryOnChange_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        TestEntity newEntity = new() { Id = TestEntityId.New(), Value = "Created" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(newEntity);
            await unitOfWork.CommitAsync();
        }

        long concurrencyToken = newEntity.ConcurrencyToken;

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            using (unitOfWork.DatabaseTriggers.HasHistory.Disable())
            {
                newEntity.Value = "Modified";
                await unitOfWork.TestEntityRepository.UpdateAsync(newEntity);
                await unitOfWork.CommitAsync();
            }
        }

        // Assert
        PagedResult<IHistoryEntry<TestEntityId>> history
            = await unitOfWork.TestEntityRepository.GetHistoriesByIdAsync(newEntity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        Assert.True(newEntity.ConcurrencyToken > concurrencyToken);
        Assert.Single(history.Data);
        Assert.Equal(newEntity.Id, history.Data[0].EntityId);
        Assert.Null(history.Data[0].PreviousValues);
        Assert.Empty(logs);
    }
}
