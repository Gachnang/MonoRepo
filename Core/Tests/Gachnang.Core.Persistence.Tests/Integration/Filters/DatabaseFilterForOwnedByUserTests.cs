using Gachnang.Core.Data;
using Gachnang.Core.Filters;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Integration.Filters;

/// <summary>
///     Tests usage of <see cref="IDatabaseFilterForOwnedByUser" /> inside
///     <see cref="Gachnang.Core.Contexts.GachnangDbContext" />.
/// </summary>
[Collection("Database")]
public sealed class DatabaseFilterForOwnedByUserTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseFilterForOwnedByUserTests" /> class.</summary>
    /// <param name="msSqlTestContainerFixture">The MS SQL test container fixture providing the test database context.</param>
    public DatabaseFilterForOwnedByUserTests(MsSqlTestContainerFixture msSqlTestContainerFixture)
    {
        _db = msSqlTestContainerFixture;
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        _serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(
                _db.GetConnectionString(nameof(DatabaseFilterForOwnedByUserTests)));
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Filter should be enabled by default and return only entities owned by the user.</summary>
    [Fact(DisplayName = "Filter_OnDisable_NoneShouldBeFilteredOut")]
    public async Task Filter_OnDisable_NoneShouldBeFilteredOut_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IDatabaseFilters databaseFilters = scope.ServiceProvider.GetRequiredService<IDatabaseFilters>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(new() { Value = value, UserId = null });
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(
                new() { Value = value, UserId = GlobalSetup.UserIdOne });
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(
                new() { Value = value, UserId = GlobalSetup.UserIdTwo });
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(
                new() { Value = value, UserId = GlobalSetup.UserIdThree });

            await unitOfWork.CommitAsync();
        }

        // Act
        using (databaseFilters.OwnedByUser.Disable())
        {
            // we get all entities and because the filter is disabled, all entities should be returned
            List<TestEntityOwnedByUser> entities = (await unitOfWork.TestEntityOwnedByUserRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();

            // Assert
            Assert.Equal(4, entities.Count);
            Assert.Single(entities, x => x.UserId == null);
            Assert.Single(entities, x => x.UserId == GlobalSetup.UserIdOne);
            Assert.Single(entities, x => x.UserId == GlobalSetup.UserIdTwo);
            Assert.Single(entities, x => x.UserId == GlobalSetup.UserIdThree);
        }
    }

    /// <summary>Filter should be enabled by default and return only entities owned by the user.</summary>
    [Fact(DisplayName = "Filter_OnEnabled_NotOwnedShouldBeFilteredOut")]
    public async Task Filter_OnEnabled_NotOwnedShouldBeFilteredOut_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Seed data
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(new() { Value = value, UserId = null });
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(
                new() { Value = value, UserId = GlobalSetup.UserIdOne });
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(
                new() { Value = value, UserId = GlobalSetup.UserIdTwo });
            await unitOfWork.TestEntityOwnedByUserRepository.AddAsync(
                new() { Value = value, UserId = GlobalSetup.UserIdThree });

            await unitOfWork.CommitAsync();
        }

        // Act
        foreach (UserId? userId in GlobalSetup.UserIds.Cast<UserId?>().Append(null))
        {
            using (authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(userId))))
            {
                // we get all entities, but only the ones owned by the user should be returned: Filter should work automatically
                IReadOnlyList<TestEntityOwnedByUser> entities
                    = (await unitOfWork.TestEntityOwnedByUserRepository.GetAllAsync())
                    .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                    .ToList();

                // Assert
                Assert.Single(entities);
                Assert.True(entities.All(x => x.UserId == userId));
            }
        }
    }
}
