using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.Contexts;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.Tenants;

/// <summary>Integration tests for <see cref="IAuthTenantRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthTenantRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthTenantRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthTenantRepositoryTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await context.Database.EnsureDeletedAsync();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Ensures a tenant can be added and retrieved by normalized name.</summary>
    [Fact(DisplayName = "AddAndGetByTenantName_ShouldPersistAndReturnTenant")]
    public async Task AddAndGetByTenantName_ShouldPersistAndReturnTenant_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthTenantRepository repository = unitOfWork.AuthTenants;

        string tenantName = "Acme";
        string normalized = tenantName.ToUpperInvariant();
        AuthTenant authTenant = new() { TenantName = tenantName, NormalizedTenantName = normalized };

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(authTenant);
            await unitOfWork.CommitAsync();
        }

        AuthTenant? byName = await repository.GetByTenantNameAsync(normalized);
        AuthTenant? byId = await repository.GetByIdAsync(authTenant.Id);

        // Assert
        Assert.NotNull(byName);
        Assert.Equal(tenantName, byName!.TenantName);
        Assert.NotNull(byId);
        Assert.Equal(authTenant.Id, byId!.Id);
    }

    /// <summary>Ensures GetByTenantNameAsync returns null if no tenant exists.</summary>
    [Fact(DisplayName = "GetByTenantNameAsync_ShouldReturnNull_WhenNotExists")]
    public async Task GetByTenantNameAsync_ShouldReturnNull_WhenNotExists_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthTenantRepository repository = unitOfWork.AuthTenants;

        // Act
        AuthTenant? result = await repository.GetByTenantNameAsync("UNKNOWN");

        // Assert
        Assert.Null(result);
    }

    /// <summary>Ensures the paged list filter by tenant name returns expected results.</summary>
    [Fact(DisplayName = "GetPagedListAsync_ShouldFilterByTenantName")]
    public async Task GetPagedListAsync_ShouldFilterByTenantName_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthTenantRepository repository = unitOfWork.AuthTenants;

        string tenantName = "WidgetCorp";
        string normalized = tenantName.ToUpperInvariant();
        AuthTenant authTenant = new() { TenantName = tenantName, NormalizedTenantName = normalized };

        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(authTenant);
            await unitOfWork.CommitAsync();
        }

        // Act
        AuthTenantRequest request = new() { TenantName = "WIDGET" };
        PagedResult<AuthTenant> result = await repository.GetPagedListAsync(request);

        // Assert
        Assert.True(result.TotalCount >= 1);
        Assert.Contains(result.Data, x => x.NormalizedTenantName.Contains("WIDGET"));
    }

    /// <summary>Ensures GetMaxConcurrencyTokenAsync returns a value after insertion.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert")]
    public async Task GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthTenantRepository repository = unitOfWork.AuthTenants;

        AuthTenant authTenant = new() { TenantName = "Foo", NormalizedTenantName = "FOO" };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(authTenant);
            await unitOfWork.CommitAsync();
        }

        // Act
        long? max = await repository.GetMaxConcurrencyTokenAsync();

        // Assert
        Assert.True(max >= authTenant.ConcurrencyToken);
    }

    /// <summary>Ensures history endpoints return entries after a change.</summary>
    [Fact(DisplayName = "Histories_ShouldReturnEntries_AfterInsert")]
    public async Task Histories_ShouldReturnEntries_AfterInsert_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthTenantRepository repository = unitOfWork.AuthTenants;

        AuthTenant authTenant = new() { TenantName = "Bar", NormalizedTenantName = "BAR" };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(authTenant);
            await unitOfWork.CommitAsync();
        }

        // Act
        PagedResult<IHistoryEntry<TenantId>> all = await repository.GetHistoriesAsync();
        PagedResult<IHistoryEntry<TenantId>> byId = await repository.GetHistoriesByIdAsync(authTenant.Id);

        // Assert
        Assert.True(all.TotalCount >= 1);
        Assert.True(byId.TotalCount >= 1);
    }
}