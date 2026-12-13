using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Integration tests for <see cref="IAuthUserTenantRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthUserTenantRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthUserTenantRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthUserTenantRepositoryTests(MsSqlTestContainerFixture db)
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

    private static AuthUser CreateUser(string name)
    {
        return new()
        {
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            Email = name + "@example.com",
            NormalizedEmail = (name + "@example.com").ToUpperInvariant(),
        };
    }

    /// <summary>Tests custom queries to ensure correct retrieval by user and tenant.</summary>
    [Fact(DisplayName = "UserTenantRepository_CustomQueries_ShouldWork")]
    public async Task UserTenantRepository_CustomQueries_ShouldWork_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserTenantRepository repo = uow.AuthUserTenants;
        IAuthUserRepository userRepo = uow.AuthUsers;
        IAuthTenantRepository authTenantRepo = uow.AuthTenants;

        AuthUser user = CreateUser("erin");
        AuthTenant authTenant = new() { TenantName = "Acme", NormalizedTenantName = "ACME" };

        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await authTenantRepo.AddAsync(authTenant);
            await uow.CommitAsync();
        }

        AuthUserTenant ut = new() { AuthUserId = user.Id, TenantId = authTenant.Id };
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(ut);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            IReadOnlyList<AuthUserTenant> byUser = await repo.GetByUserIdAsync(user.Id);
            IReadOnlyList<AuthUserTenant> byTenant = await repo.GetByTenantIdAsync(authTenant.Id);
            AuthUserTenant? byBoth = await repo.GetByUserIdAndTenantIdAsync(user.Id, authTenant.Id);
            Assert.Single(byUser);
            Assert.Single(byTenant);
            Assert.NotNull(byBoth);
        }
    }

    /// <summary>Tests retrieval of the maximum concurrency token and history entries.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAndHistories_ShouldWork")]
    public async Task GetMaxConcurrencyTokenAndHistories_ShouldWork_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserTenantRepository repo = uow.AuthUserTenants;
        IAuthUserRepository userRepo = uow.AuthUsers;
        IAuthTenantRepository authTenantRepo = uow.AuthTenants;

        AuthUser user = CreateUser("frank");
        AuthTenant authTenant = new() { TenantName = "Beta", NormalizedTenantName = "BETA" };

        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await authTenantRepo.AddAsync(authTenant);
            await uow.CommitAsync();
        }

        AuthUserTenant ut = new() { AuthUserId = user.Id, TenantId = authTenant.Id };
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(ut);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            long? max = await repo.GetMaxConcurrencyTokenAsync();
            PagedResult<IHistoryEntry<AuthUserTenantId>> all = await repo.GetHistoriesAsync();
            PagedResult<IHistoryEntry<AuthUserTenantId>> byId = await repo.GetHistoriesByIdAsync(ut.Id);
            Assert.True(max > 0);
            Assert.True(all.TotalCount >= 1);
            Assert.True(byId.TotalCount >= 1);
        }
    }
}
