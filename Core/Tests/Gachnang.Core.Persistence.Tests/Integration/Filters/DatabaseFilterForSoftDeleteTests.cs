using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Filters;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Filters;

/// <summary>Tests usage of database filter for soft delete inside a DbContext.</summary>
[Collection("Database")]
public sealed class DatabaseFilterForSoftDeleteTests : IAsyncLifetime
{
    /// <summary>The database fixture for SQL Server test container.</summary>
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>The service provider for the test scope.</summary>
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseFilterForSoftDeleteTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseFilterForSoftDeleteTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseFilterForSoftDeleteTests)),
            sc => sc.AddFakeLogger(
                minLogLevelPerCategory: new(StringComparer.Ordinal)
                {
                    { typeof(TestEntityRepository).FullName!, LogLevel.Trace },
                }));
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Filter should be enabled by default.</summary>
    [Fact(DisplayName = "Filter_OnEnabled_DeletedShouldBeFilteredOut")]
    public async Task Filter_OnEnabled_DeletedShouldBeFilteredOut_Async()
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
        IReadOnlyList<TestEntity> entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
            .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
            .ToList();

        // Assert
        Assert.True(filter.IsEnabled);
        Assert.Single(entities);
        Assert.DoesNotContain(entities, x => x.IsDeleted);
    }

    /// <summary>Filter should be disabled when <see cref="IDisposable.Dispose" /> is called.</summary>
    [Fact(DisplayName = "Filter_OnDisable_NoneShouldBeFilteredOut")]
    public async Task Filter_OnDisable_NoneShouldBeFilteredOut_Async()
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
            Assert.False(filter.IsEnabled);
            entities = (await unitOfWork.TestEntityRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();
        }

        // Assert
        Assert.True(filter.IsEnabled);
        Assert.Equal(2, entities.Count);
        Assert.Contains(entities, x => x.IsDeleted);
    }
}
