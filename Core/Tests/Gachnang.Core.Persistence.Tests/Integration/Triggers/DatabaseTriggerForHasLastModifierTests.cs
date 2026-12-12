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

/// <summary>Tests usage of last modifier trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForHasLastModifierTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasLastModifierTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForHasLastModifierTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForHasLastModifierTests)),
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

    /// <summary>Trigger should be enabled by default and save entities LastModifier by the user.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetLastModifier_ByUser")]
    public async Task Trigger_OnEnabled_ShouldHaveSetLastModifier_ByUser_Async()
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
                    entity.Value = "ChangedByUser";
                    userIdToEntity[userId] = await unitOfWork.TestEntityRepository.UpdateAsync(entity);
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
            Assert.Equal(userId, entityFromDb.LastModifierId);
        }

        Assert.Empty(logs);
    }

    /// <summary>Trigger should be enabled by default and save entities LastModifier by the impersonator.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetLastModifier_ByImpersonator")]
    public async Task Trigger_OnEnabled_ShouldHaveSetLastModifier_ByImpersonator_Async()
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
                    entity.Value = "ChangedByUser";
                    userIdToEntity[userId] = await unitOfWork.TestEntityRepository.UpdateAsync(entity);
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
                Assert.Equal(userId, entityFromDb.LastModifierId);
            }
        }

        Assert.Empty(logs);
    }

    /// <summary>When Trigger is disabled, saved entities should not have a set LastModifier.</summary>
    [Fact(DisplayName = "Trigger_OnDisabled_ShouldNotHaveSetLastModifier")]
    public async Task Trigger_OnDisabled_ShouldNotHaveSetLastModifier_Async()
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
                    using (unitOfWork.DatabaseTriggers.HasLastModifier.Disable())
                    {
                        entity.Value = "ChangedByUser";
                        userIdToEntity[userId] = await unitOfWork.TestEntityRepository.UpdateAsync(entity);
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
                Assert.Null(entityFromDb.LastModifierId);
            }
        }

        Assert.Empty(logs);
    }
}
