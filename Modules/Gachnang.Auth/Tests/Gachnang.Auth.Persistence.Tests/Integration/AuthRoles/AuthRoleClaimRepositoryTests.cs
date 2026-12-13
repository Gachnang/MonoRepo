using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>Integration tests for <see cref="IAuthRoleClaimRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthRoleClaimRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleClaimRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRoleClaimRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Creates a new <see cref="AuthRole" /> instance with the specified name.</summary>
    /// <param name="name">The name of the role.</param>
    /// <returns>A new <see cref="AuthRole" /> with the provided name and normalized name.</returns>
    private static AuthRole CreateRole(string name)
    {
        return new() { Name = name, NormalizedName = name.ToUpperInvariant() };
    }

    /// <summary>
    ///     Tests that role claims can be retrieved by role ID and that history and concurrency token features work as
    ///     expected.
    /// </summary>
    [Fact(DisplayName = "GetByRoleId_And_Histories_ShouldWork")]
    public async Task GetByRoleId_And_Histories_ShouldWork_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleRepository roleRepo = uow.AuthRoles;
        IAuthRoleClaimRepository repo = uow.AuthRoleClaims;

        AuthRole role = CreateRole("Rc");
        await using (await uow.BeginAsync())
        {
            await roleRepo.AddAsync(role);
            await uow.CommitAsync();
        }

        AuthRoleClaim c1 = new() { RoleId = role.Id, ClaimType = "perm", ClaimValue = "do" };
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(c1);
            await uow.CommitAsync();
        }

        IReadOnlyList<AuthRoleClaim> list = await repo.GetByRoleIdAsync(role.Id);
        long? max = await repo.GetMaxConcurrencyTokenAsync();
        PagedResult<IHistoryEntry<int>> all = await repo.GetHistoriesAsync();
        PagedResult<IHistoryEntry<int>> byId = await repo.GetHistoriesByIdAsync(c1.Id);

        Assert.Single(list);
        Assert.True(max > 0);
        Assert.True(all.TotalCount >= 1);
        Assert.True(byId.TotalCount >= 1);
    }
}
