using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Filters;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of soft-delete trigger inside database context.</summary>
[Collection("Database")]
public sealed class DatabaseTriggerForSoftDeleteTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForSoftDeleteTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForSoftDeleteTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForSoftDeleteTests)),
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

    /// <summary>Entities should be soft deleted when <see cref="TestEntity.IsDeleted" /> is set to <see langword="false" />.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldSoftDelete_WhenIsDeleteIsFalse")]
    public async Task Trigger_OnEnabled_ShouldSoftDelete_WhenIsDeleteIsFalse_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IDatabaseFilterForSoftDelete filter = scope.ServiceProvider.GetRequiredService<IDatabaseFilterForSoftDelete>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value, IsDeleted = true });
            await unitOfWork.CommitAsync();
        }

        // Act
        List<TestEntity> entities;
        using (filter.Disable())
        {
            entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();
        }

        Assert.Equal(2, entities.Count);
        Assert.Single(entities, x => x.IsDeleted);
        Assert.Single(entities, x => !x.IsDeleted);

        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.RemoveRangeAsync(entities);
            await unitOfWork.CommitAsync();
        }

        // Assert
        using (filter.Disable())
        {
            Assert.False(filter.IsEnabled);
            entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();
        }

        Assert.Single(entities);
        Assert.True(entities.All(x => x.IsDeleted));
    }

    /// <summary>Entities should be hard deleted when <see cref="TestEntity.IsDeleted" /> is set to <see langword="true" />.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHardDelete_WhenIsDeleteIsTrue")]
    public async Task Trigger_OnEnabled_ShouldHardDelete_WhenIsDeleteIsTrue_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IDatabaseFilterForSoftDelete filter = scope.ServiceProvider.GetRequiredService<IDatabaseFilterForSoftDelete>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value, IsDeleted = true });
            await unitOfWork.CommitAsync();
        }

        // Act
        List<TestEntity> entities;
        using (filter.Disable())
        {
            entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();
        }

        Assert.Equal(2, entities.Count);
        Assert.Single(entities, x => x.IsDeleted);

        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.RemoveRangeAsync(entities);
            await unitOfWork.CommitAsync();
        }

        // Assert
        using (filter.Disable())
        {
            Assert.False(filter.IsEnabled);
            entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();
        }

        Assert.Single(entities);
        Assert.True(entities.All(x => x.IsDeleted));
    }
}
