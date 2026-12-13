using Gachnang.Core.Data;
using Gachnang.Core.Filters;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Integration.Filters;

/// <summary>
///     Tests usage of <see cref="IDatabaseFilterForOwnedByTenant" /> inside
///     <see cref="Gachnang.Core.Contexts.GachnangDbContext" />.
/// </summary>
[Collection("Database")]
public sealed class DatabaseFilterForOwnedByTenantTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseFilterForOwnedByTenantTests" /> class.</summary>
    /// <param name="databaseContextCollection">The MS SQL test container fixture providing the test database context.</param>
    public DatabaseFilterForOwnedByTenantTests(MsSqlTestContainerFixture databaseContextCollection)
    {
        _db = databaseContextCollection;
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        _serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(
                _db.GetConnectionString(nameof(DatabaseFilterForOwnedByTenantTests)));
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Filter should be enabled by default and return only entities owned by the tenant.</summary>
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
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(new() { Value = value, TenantId = null });
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                new() { Value = value, TenantId = GlobalSetup.TenantIdOne });
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                new() { Value = value, TenantId = GlobalSetup.TenantIdTwo });
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                new() { Value = value, TenantId = GlobalSetup.TenantIdThree });

            await unitOfWork.CommitAsync();
        }

        // Act
        using (databaseFilters.OwnedByTenant.Disable())
        {
            List<TestEntityOwnedByTenant> entities = (await unitOfWork.TestEntityOwnedByTenantRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();

            Assert.Equal(4, entities.Count);
            Assert.Single(entities, x => x.TenantId == null);
            Assert.Single(entities, x => x.TenantId == GlobalSetup.TenantIdOne);
            Assert.Single(entities, x => x.TenantId == GlobalSetup.TenantIdTwo);
            Assert.Single(entities, x => x.TenantId == GlobalSetup.TenantIdThree);
        }
    }

    /// <summary>Filter should be enabled by default and return only entities owned by the tenant.</summary>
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
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(new() { Value = value, TenantId = null });
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                new() { Value = value, TenantId = GlobalSetup.TenantIdOne });
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                new() { Value = value, TenantId = GlobalSetup.TenantIdTwo });
            await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                new() { Value = value, TenantId = GlobalSetup.TenantIdThree });

            await unitOfWork.CommitAsync();
        }

        // Act
        foreach (TenantId? tenantId in GlobalSetup.TenantIds.Cast<TenantId?>().Append(null))
        {
            using (authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(tenantId: tenantId))))
            {
                IReadOnlyList<TestEntityOwnedByTenant> entities
                    = (await unitOfWork.TestEntityOwnedByTenantRepository.GetAllAsync())
                    .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                    .ToList();

                Assert.Single(entities);
                Assert.True(entities.All(x => x.TenantId == tenantId));
            }
        }
    }
}
