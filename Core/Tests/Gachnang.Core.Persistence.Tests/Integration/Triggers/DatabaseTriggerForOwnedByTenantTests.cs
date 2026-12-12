using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Extensions;
using Gachnang.Core.Filters;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Triggers;

/// <summary>Tests usage of owned-by-tenant trigger inside database context.</summary>
[Collection("Database")]
public class DatabaseTriggerForOwnedByTenantTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForOwnedByTenantTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public DatabaseTriggerForOwnedByTenantTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(DatabaseTriggerForOwnedByTenantTests)),
            sc => sc.AddFakeLogger(
                minLogLevelPerCategory: new(StringComparer.Ordinal)
                {
                    { typeof(TestEntityOwnedByTenantRepository).FullName!, LogLevel.Debug },
                    { typeof(TestUnitOfWork).FullName!, LogLevel.Debug },
                }));
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Trigger should be enabled by default and save entities as owned by the tenant.</summary>
    [Fact(DisplayName = "Trigger_OnEnabled_ShouldHaveSetTenantId")]
    public async Task Trigger_OnEnabled_ShouldHaveSetTenantId_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthenticationState authenticationState = scope.ServiceProvider.GetRequiredService<IAuthenticationState>();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Value is to scope the data
        string value = Guid.NewGuid().ToString("N");

        // Act
        foreach (TenantId? tenantId in GlobalSetup.TenantIds.Cast<TenantId?>().Append(null))
        {
            using (authenticationState.Change(new(AbstractGlobalSetup.CreateClaimsPrincipal(tenantId: tenantId))))
            {
                await using (await unitOfWork.BeginAsync())
                {
                    await unitOfWork.TestEntityOwnedByTenantRepository.AddAsync(
                        new() { Id = TestEntityId.New(), Value = value });
                    await unitOfWork.CommitAsync();
                }
            }
        }

        // Assert
        IDatabaseFilters databaseFilters = scope.ServiceProvider.GetRequiredService<IDatabaseFilters>();

        using (databaseFilters.OwnedByTenant.Disable())
        {
            List<TestEntityOwnedByTenant> entities = (await unitOfWork.TestEntityOwnedByTenantRepository.GetAllAsync())
                .Where(e => string.Equals(e.Value, value, StringComparison.Ordinal))
                .ToList();

            Assert.Equal(4, entities.Count);
            Assert.Contains(entities, e => e.TenantId == null);
            Assert.Contains(entities, e => e.TenantId == GlobalSetup.TenantIdOne);
            Assert.Contains(entities, e => e.TenantId == GlobalSetup.TenantIdTwo);
            Assert.Contains(entities, e => e.TenantId == GlobalSetup.TenantIdThree);
        }
    }
}
