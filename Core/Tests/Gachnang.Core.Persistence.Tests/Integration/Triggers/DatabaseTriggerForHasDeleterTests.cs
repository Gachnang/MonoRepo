using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Logger;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of deleter trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasDeleterTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasDeleterTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasDeleterTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasDeleterTests)),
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

    /// <summary>Trigger should be enabled by default and save entities deleted by the user.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetDeleter_ByUser")]
    public async Task Trigger_OnEnabled_ShouldHaveSetDeleter_ByUser_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        Dictionary<UserId, TestEntity> userIdToEntity = new();
        await using (await unitOfWork.BeginAsync())
        {
            foreach (UserId userId in GlobalSetup.UserIds)
            {
                userIdToEntity.Add(
                    userId,
                    await unitOfWork.TestEntityRepository.AddAsync(new() { Value = "CreatedByUser" }));
            }

            await unitOfWork.CommitAsync();
        }

        // Act
        foreach ((UserId userId, TestEntity entity) in userIdToEntity)
        {
            using (authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(userId))))
            {
                await using (await unitOfWork.BeginAsync())
                {
                    userIdToEntity[userId] = (await unitOfWork.TestEntityRepository.RemoveAsync(entity))!;
                    await unitOfWork.CommitAsync();
                }
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();
        using (unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            foreach ((UserId userId, TestEntity entity) in userIdToEntity)
            {
                TestEntity? entityFromDb = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
                Assert.NotNull(entityFromDb);
                Assert.True(entityFromDb.IsDeleted);
                Assert.Equal(userId, entityFromDb.DeleterId);
            }
        }

        Assert.Empty(logs);
    }

    /// <summary>Trigger should be enabled by default and save entities deleted by the impersonator.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetDeleter_ByImpersonator")]
    public async Task Trigger_OnEnabled_ShouldHaveSetDeleter_ByImpersonator_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        Dictionary<UserId, TestEntity> userIdToEntity = new();
        await using (await unitOfWork.BeginAsync())
        {
            foreach (UserId userId in GlobalSetup.UserIds)
            {
                userIdToEntity.Add(
                    userId,
                    await unitOfWork.TestEntityRepository.AddAsync(new() { Value = "CreatedByUser" }));
            }

            await unitOfWork.CommitAsync();
        }

        // Act
        foreach ((UserId userId, TestEntity entity) in userIdToEntity)
        {
            using (authenticationState.Change(
                       new(
                           AbstractGlobalSetup.CreateClaimsPrincipal(
                               GlobalSetup.UserIdOne,
                               impersonatorUserId: userId))))
            {
                await using (await unitOfWork.BeginAsync())
                {
                    userIdToEntity[userId] = (await unitOfWork.TestEntityRepository.RemoveAsync(entity))!;
                    await unitOfWork.CommitAsync();
                }
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();
        using (unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            foreach ((UserId userId, TestEntity entity) in userIdToEntity)
            {
                TestEntity? entityFromDb = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
                Assert.NotNull(entityFromDb);
                Assert.True(entityFromDb.IsDeleted);
                Assert.Equal(userId, entityFromDb.DeleterId);
            }
        }

        Assert.Empty(logs);
    }

    /// <summary>When Trigger is disabled, saved entities should not have a set deleter.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotHaveSetDeleter")]
    public async Task Trigger_OnDisabled_ShouldNotHaveSetDeleter_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        Dictionary<UserId, TestEntity> userIdToEntity = new();
        await using (await unitOfWork.BeginAsync())
        {
            foreach (UserId userId in GlobalSetup.UserIds)
            {
                userIdToEntity.Add(
                    userId,
                    await unitOfWork.TestEntityRepository.AddAsync(new() { Value = "CreatedByUser" }));
            }

            await unitOfWork.CommitAsync();
        }

        // Act
        foreach ((UserId userId, TestEntity entity) in userIdToEntity)
        {
            using (authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(userId))))
            {
                await using (await unitOfWork.BeginAsync())
                {
                    using (unitOfWork.DatabaseTriggers.HasDeleter.Disable())
                    {
                        userIdToEntity[userId] = (await unitOfWork.TestEntityRepository.RemoveAsync(entity))!;
                        await unitOfWork.CommitAsync();
                    }
                }
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();
        using (unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            foreach ((UserId _, TestEntity entity) in userIdToEntity)
            {
                TestEntity? entityFromDb = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
                Assert.NotNull(entityFromDb);
                Assert.True(entityFromDb.IsDeleted);
                Assert.Null(entityFromDb.DeleterId);
            }
        }

        Assert.Empty(logs);
    }
}