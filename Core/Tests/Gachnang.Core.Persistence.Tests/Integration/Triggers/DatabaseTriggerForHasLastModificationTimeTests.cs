using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of last modification time trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasLastModificationTimeTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private FakeTimeProvider _fakeTimeProvider = null!;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasLastModificationTimeTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasLastModificationTimeTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _fakeTimeProvider = new();
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasLastModificationTimeTests)),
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

    /// <summary>
    ///     Trigger should be enabled by default and saved entities should have a set Last Modification Time when not set
    ///     explicitly.
    /// </summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetLastModificationTime")]
    public async Task Trigger_OnEnabled_ShouldHaveSetLastModificationTime_Async()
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

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        List<TestEntity> entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
            .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
            .ToList();

        // Act
        // Change the time
        fakedTime = fakedTime.AddDays(2);
        _fakeTimeProvider.SetUtcNow(fakedTime);
        await using (await unitOfWork.BeginAsync())
        {
            foreach (TestEntity entity in entities)
            {
                entity.Value += "Changed";
            }

            await unitOfWork.TestEntityRepository.UpdateRangeAsync(entities);
            await unitOfWork.CommitAsync();
        }

        // Assert
        List<TestEntity> savedEntities = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true))
            .Where(e => string.Equals(e.Value, value + "Changed", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(entities.Count, savedEntities.Count);
        foreach (TestEntity savedEntity in savedEntities)
        {
            Assert.Equal(fakedTime, savedEntity.LastModificationTime);
        }
    }

    /// <summary>When Trigger is disabled, saved entities should not have a set Last Modification Time.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotHaveSetLastModificationTime")]
    public async Task Trigger_OnDisabled_ShouldNotHaveSetLastModificationTime_Async()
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

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        List<TestEntity> entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
            .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
            .ToList();

        // Act
        // Change the time
        fakedTime = fakedTime.AddDays(2);
        _fakeTimeProvider.SetUtcNow(fakedTime);
        // update entities with disabled trigger
        await using (await unitOfWork.BeginAsync())
        {
            using (unitOfWork.DatabaseTriggers.HasLastModificationTime.Disable())
            {
                foreach (TestEntity entity in entities)
                {
                    entity.Value += "Changed";
                }

                await unitOfWork.TestEntityRepository.UpdateRangeAsync(entities);
                await unitOfWork.CommitAsync();
            }
        }

        // Assert
        List<TestEntity> savedEntities = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true))
            .Where(e => string.Equals(e.Value, value + "Changed", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(entities.Count, savedEntities.Count);
        foreach (TestEntity savedEntity in savedEntities)
        {
            Assert.NotEqual(fakedTime, savedEntity.LastModificationTime);
        }
    }
}
