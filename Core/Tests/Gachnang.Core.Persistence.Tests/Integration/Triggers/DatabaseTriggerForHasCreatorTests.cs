using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.Logger;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of creator trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasCreatorTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasCreatorTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasCreatorTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasCreatorTests)),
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

    /// <summary>Trigger should be enabled by default and save entities created by the user.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetCreator_ByUser")]
    public async Task Trigger_OnEnabled_ShouldHaveSetCreator_ByUser_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        Dictionary<UserId, TestEntity> userIdToEntity = new();
        foreach (UserId userId in GlobalSetup.UserIds)
        {
            using (authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(userId))))
            {
                await using (await unitOfWork.BeginAsync())
                {
                    userIdToEntity.Add(
                        userId,
                        await unitOfWork.TestEntityRepository.AddAsync(new() { Value = "CreatedByUser" }));
                    await unitOfWork.CommitAsync();
                }
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        foreach ((UserId userId, TestEntity entity) in userIdToEntity)
        {
            TestEntity? entityFromDb = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
            Assert.NotNull(entityFromDb);
            Assert.Equal(userId, entityFromDb.CreatorId);
        }

        Assert.Empty(logs);
    }

    /// <summary>Trigger should be enabled by default and save entities created by the impersonator.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetCreator_ByImpersonator")]
    public async Task Trigger_OnEnabled_ShouldHaveSetCreator_ByImpersonator_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        Dictionary<UserId, TestEntity> userIdToEntity = new();
        foreach (UserId userId in GlobalSetup.UserIds)
        {
            using (authenticationState.Change(
                       new(
                           AbstractGlobalSetup.CreateClaimsPrincipal(
                               GlobalSetup.UserIdOne,
                               impersonatorUserId: userId))))
            {
                await using (await unitOfWork.BeginAsync())
                {
                    userIdToEntity.Add(
                        userId,
                        await unitOfWork.TestEntityRepository.AddAsync(new() { Value = "CreatedByImpersonator" }));
                    await unitOfWork.CommitAsync();
                }
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        foreach ((UserId userId, TestEntity entity) in userIdToEntity)
        {
            TestEntity? entityFromDb = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
            Assert.NotNull(entityFromDb);
            Assert.Equal(userId, entityFromDb.CreatorId);
        }

        Assert.Empty(logs);
    }

    /// <summary>When Trigger is disabled, saved entities should not have a set creator.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotHaveSetCreator")]
    public async Task Trigger_OnDisabled_ShouldNotHaveSetCreator_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntity entity;
        await using (await unitOfWork.BeginAsync())
        {
            using (unitOfWork.DatabaseTriggers.HasCreator.Disable())
            {
                entity = await unitOfWork.TestEntityRepository.AddAsync(new() { Value = "CreatedByUser" });
                await unitOfWork.CommitAsync();
            }
        }

        // Assert
        FakeLoggerFactory logger = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = logger.Logs.ToList();

        TestEntity? entityFromDb = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
        Assert.NotNull(entityFromDb);
        Assert.Null(entityFromDb.CreatorId);
        Assert.Empty(logs);
    }
}
