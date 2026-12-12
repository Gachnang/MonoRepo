using System.Globalization;
using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Logger;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Repositories;

/// <summary>Tests usage of generic repository inside unit of work.</summary>
[Collection("Database")]
public class RepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="RepositoryTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public RepositoryTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(RepositoryTests)),
            sc =>
            {
                sc.AddFakeLogger(
                    minLogLevelPerCategory: new(StringComparer.Ordinal)
                    {
                        { typeof(TestEntityRepository).FullName!, LogLevel.Trace },
                    });
            });
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Tests the successful addition of entity to the repository.</summary>
    [Fact(DisplayName = "Add_Successfully")]
    public async Task Add_Successfully_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        TestEntity entity = new();

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        TestEntity? result = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
        Assert.NotEqual(Guid.Empty, entity.Id.Value);
    }

    /// <summary>Tests the successful addition of entities to the repository.</summary>
    [Fact(DisplayName = "AddRange_Successfully")]
    public async Task AddRange_Successfully_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        List<TestEntity> entities = Enumerable
            .Range(0, 5)
            .Select(i => new TestEntity { Value = i.ToString(CultureInfo.InvariantCulture) })
            .ToList();

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            entities = new(await unitOfWork.TestEntityRepository.AddRangeAsync(entities));
            await unitOfWork.CommitAsync();
        }

        // Assert
        IReadOnlyList<TestEntity> result
            = await unitOfWork.TestEntityRepository.GetByIdsAsync(entities.Select(e => e.Id));
        Assert.Equal(5, entities.Count);
        Assert.Equal(5, result.Count);

        foreach (TestEntity entity in entities)
        {
            TestEntity? resultEntity = result.FirstOrDefault(e => e.Id == entity.Id);
            Assert.NotNull(resultEntity);
            Assert.Equal(entity.Value, resultEntity.Value);
        }
    }

    /// <summary>Tests the successful removal of entity from the repository.</summary>
    [Fact(DisplayName = "RemoveAsync_Successfully")]
    public async Task RemoveAsync_Successfully_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        TestEntity entity = (await unitOfWork.TestEntityRepository.GetAllAsync())[0];

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.RemoveAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        TestEntity? result = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger
            .Logs.Where(l => string.Equals(
                l.CategoryName,
                typeof(TestEntityRepository).FullName,
                StringComparison.Ordinal))
            .ToList();

        Assert.NotEqual(Guid.Empty, entity.Id.Value);
        Assert.Null(result);
        Assert.Empty(logs);
    }

    /// <summary>Tests that removal fails when entity is tracked as NoTracking.</summary>
    [Fact(DisplayName = "RemoveAsync_Fails_When_AsNoTracking")]
    public async Task RemoveAsync_Fails_When_AsNoTracking_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        TestEntity entity
            = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true)).First(e =>
                string.Equals(e.Value, value, StringComparison.Ordinal));

        // Act & Assert
        await using (await unitOfWork.BeginAsync())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await unitOfWork.TestEntityRepository.RemoveAsync(entity));
        }
    }

    /// <summary>Tests that removal fails when entity is tracked as NoTracking and context cleared.</summary>
    [Fact(DisplayName = "RemoveAsync_Fails_When_AsNoTrackingAndContextCleared")]
    public async Task RemoveAsync_Fails_When_AsNoTrackingAndContextCleared_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        TestEntity entity
            = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true)).First(e =>
                string.Equals(e.Value, value, StringComparison.Ordinal));

        scope.ServiceProvider.GetRequiredService<TestDbContext>().ChangeTracker.Clear();

        // Act & Assert
        await using (await unitOfWork.BeginAsync())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await unitOfWork.TestEntityRepository.RemoveAsync(entity));
        }
    }

    /// <summary>Tests the successful update of entity in the repository.</summary>
    [Fact(DisplayName = "UpdateAsync_Successfully")]
    public async Task UpdateAsync_Successfully_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        TestEntity entity
            = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true)).First(e =>
                string.Equals(e.Value, value, StringComparison.Ordinal));

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            entity.Value = "Updated Value";
            await unitOfWork.TestEntityRepository.UpdateAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        TestEntity? result = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);

        Assert.NotEqual(Guid.Empty, entity.Id.Value);
        Assert.NotNull(result);
        Assert.Equal("Updated Value", result.Value);
    }

    /// <summary>Tests the successful update of entity to the repository that was received with AsNoTracking.</summary>
    [Fact(DisplayName = "UpdateAsync_Successfully_AsNoTracking")]
    public async Task UpdateAsync_Successfully_AsNoTracking_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        TestEntity entity
            = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true)).First(e =>
                string.Equals(e.Value, value, StringComparison.Ordinal));

        // Act
        entity.Value = "Updated Value"; // update outside UoW, normally throws when tracked
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.UpdateAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        TestEntity? result = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger
            .Logs.Where(l => string.Equals(
                l.CategoryName,
                typeof(TestEntityRepository).FullName,
                StringComparison.Ordinal))
            .ToList();

        Assert.NotEqual(Guid.Empty, entity.Id.Value);
        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
        Assert.Single(logs);
        Assert.True(logs.TrueForAll(log => log.LogLevel == LogLevel.Warning));
    }

    /// <summary>
    ///     Tests the successful update of entity to the repository that was received with AsNoTracking and context
    ///     cleared.
    /// </summary>
    [Fact(DisplayName = "UpdateAsync_Successfully_AsNoTrackingAndContextCleared")]
    public async Task UpdateAsync_Successfully_AsNoTrackingAndContextCleared_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(new() { Value = value });
            await unitOfWork.CommitAsync();
        }

        TestEntity entity
            = (await unitOfWork.TestEntityRepository.GetAllAsync(asNoTracking: true)).First(e =>
                string.Equals(e.Value, value, StringComparison.Ordinal));

        scope.ServiceProvider.GetRequiredService<TestDbContext>().ChangeTracker.Clear();

        // Act
        entity.Value = "Updated Value"; // update outside UoW, normally throws when tracked
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.UpdateAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        TestEntity? result = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger
            .Logs.Where(l => string.Equals(
                l.CategoryName,
                typeof(TestEntityRepository).FullName,
                StringComparison.Ordinal))
            .ToList();

        Assert.NotEqual(Guid.Empty, entity.Id.Value);
        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
        Assert.Single(logs);
        Assert.True(logs.TrueForAll(log => log.LogLevel == LogLevel.Warning));
    }

    /// <summary>Tests the successful retrieval of entity by ID from the repository.</summary>
    [Fact(DisplayName = "GetById_Successfully")]
    public async Task GetById_Successfully_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        TestEntity entity = new();
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        // Act
        TestEntity? result = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(entity.Id, result.Id);
    }

    /// <summary>Tests the successful retrieval of all entities from the repository.</summary>
    [Fact(DisplayName = "GetAll_Successfully")]
    public async Task GetAll_Successfully_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        TestEntity entity1 = new() { Value = value };
        TestEntity entity2 = new() { Value = value };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity1);
            await unitOfWork.TestEntityRepository.AddAsync(entity2);
            await unitOfWork.CommitAsync();
        }

        // Act
        List<TestEntity> result = (await unitOfWork.TestEntityRepository.GetAllAsync())
            .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
            .ToList();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count); // 2 from seed (not deleted ones) + 2 added by this test
        Assert.Contains(result, e => e.Id == entity1.Id);
        Assert.Contains(result, e => e.Id == entity2.Id);
    }
}
