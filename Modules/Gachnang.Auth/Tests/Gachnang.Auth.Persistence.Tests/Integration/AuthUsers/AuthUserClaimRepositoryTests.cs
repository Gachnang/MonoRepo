using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Integration tests for <see cref="IAuthUserClaimRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthUserClaimRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthUserClaimRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthUserClaimRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Creates a new <see cref="AuthUser" /> instance with the specified name.</summary>
    /// <param name="name">The name of the user.</param>
    /// <returns>A new <see cref="AuthUser" /> with the provided name and normalized name.</returns>
    private static AuthUser CreateUser(string name)
    {
        return new()
        {
            Id = Guid.NewGuid(),
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            Email = name + "@example.com",
            NormalizedEmail = (name + "@example.com").ToUpperInvariant(),
        };
    }

    /// <summary>Tests that user claims can be retrieved by user ID.</summary>
    [Fact(DisplayName = "GetByUserIdAsync_ShouldReturnClaims_ForUser")]
    public async Task GetByUserIdAsync_ShouldReturnClaims_ForUser_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserClaimRepository repo = uow.AuthUserClaims;
        IAuthUserRepository userRepo = uow.AuthUsers;

        AuthUser user = CreateUser("alice");
        AuthUserClaim claim = new() { UserId = user.Id, ClaimType = "role", ClaimValue = "admin" };

        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await repo.AddAsync(claim);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            IReadOnlyList<AuthUserClaim> list = await repo.GetByUserIdAsync(user.Id);
            Assert.Contains(
                list,
                c => c.ClaimType != null &&
                     c.ClaimType.Equals("role", StringComparison.Ordinal) &&
                     c.ClaimValue != null &&
                     c.ClaimValue.Equals("admin", StringComparison.Ordinal));
        }
    }

    /// <summary>Tests that the maximum concurrency token is returned correctly after inserting a user claim.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert")]
    public async Task GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserClaimRepository repo = uow.AuthUserClaims;
        IAuthUserRepository userRepo = uow.AuthUsers;

        AuthUser user = CreateUser("bob");
        AuthUserClaim claim = new() { UserId = user.Id, ClaimType = "scope", ClaimValue = "read" };

        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await repo.AddAsync(claim);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            long? max = await repo.GetMaxConcurrencyTokenAsync();
            Assert.True(max > 0);
        }
    }

    /// <summary>Tests that history entries are returned after inserting a user claim.</summary>
    [Fact(DisplayName = "Histories_ShouldReturnEntries_AfterInsert")]
    public async Task Histories_ShouldReturnEntries_AfterInsert_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserClaimRepository repo = uow.AuthUserClaims;
        IAuthUserRepository userRepo = uow.AuthUsers;

        AuthUser user = CreateUser("carol");
        AuthUserClaim claim = new() { UserId = user.Id, ClaimType = "perm", ClaimValue = "x" };

        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await repo.AddAsync(claim);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            PagedResult<IHistoryEntry<int>> all = await repo.GetHistoriesAsync();
            PagedResult<IHistoryEntry<int>> byId = await repo.GetHistoriesByIdAsync(claim.Id);
            Assert.True(all.TotalCount >= 1);
            Assert.True(byId.TotalCount >= 1);
        }
    }
}