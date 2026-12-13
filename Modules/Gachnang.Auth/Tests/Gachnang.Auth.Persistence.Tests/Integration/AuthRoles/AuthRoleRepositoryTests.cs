using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>Integration tests for <see cref="IAuthRoleRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthRoleRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRoleRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Creates a new <see cref="AuthRole" /> instance with the specified name and public flag.</summary>
    /// <param name="name">The name of the role.</param>
    /// <param name="isPublic">Indicates whether the role is public.</param>
    /// <returns>A new <see cref="AuthRole" /> with the provided name, normalized name, and public flag.</returns>
    private static AuthRole CreateRole(string name, bool isPublic = false)
    {
        return new() { Name = name, NormalizedName = name.ToUpperInvariant(), IsPublic = isPublic };
    }

    /// <summary>Tests that paged list retrieval filters roles by name as expected.</summary>
    [Fact(DisplayName = "GetPagedListAsync_ShouldFilterByName")]
    public async Task GetPagedListAsync_ShouldFilterByName_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleRepository repo = uow.AuthRoles;

        AuthRole role = CreateRole("Manager");
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(role);
            await uow.CommitAsync();
        }

        AuthRolePrivateRequest privateRequest = new() { Name = "MAN" };
        PagedResult<AuthRole> result = await repo.GetPagedListAsync(privateRequest);

        Assert.True(result.TotalCount >= 1);
        Assert.Contains(result.Data, r => r.NormalizedName!.Contains("MAN"));
    }

    /// <summary>Tests that roles can be retrieved by name and that exclusion by ID works as expected.</summary>
    [Fact(DisplayName = "GetByRoleNameAsync_ShouldExcludeProvidedId")]
    public async Task GetByRoleNameAsync_ShouldExcludeProvidedId_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleRepository repo = uow.AuthRoles;

        AuthRole role = CreateRole("Admin");
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(role);
            await uow.CommitAsync();
        }

        AuthRole? nullExcluded = await repo.GetByRoleNameAsync("ADMIN", role.Id);
        AuthRole? found = await repo.GetByRoleNameAsync("ADMIN");
        Assert.Null(nullExcluded);
        Assert.NotNull(found);
    }

    /// <summary>Tests that the maximum concurrency token and history entries are returned correctly after inserting a role.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_And_Histories_ShouldWork")]
    public async Task GetMaxConcurrencyTokenAsync_And_Histories_ShouldWork_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleRepository repo = uow.AuthRoles;

        AuthRole role = CreateRole("Auditor");
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(role);
            await uow.CommitAsync();
        }

        long? max = await repo.GetMaxConcurrencyTokenAsync();
        PagedResult<IHistoryEntry<Guid>> all = await repo.GetHistoriesAsync();
        PagedResult<IHistoryEntry<Guid>> byId = await repo.GetHistoriesByIdAsync(role.Id);

        Assert.True(max > 0);
        Assert.True(all.TotalCount >= 1);
        Assert.True(byId.TotalCount >= 1);
    }
}
