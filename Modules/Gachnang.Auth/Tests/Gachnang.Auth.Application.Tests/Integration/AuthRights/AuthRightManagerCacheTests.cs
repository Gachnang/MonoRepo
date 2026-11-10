using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core.Caching;
using Gachnang.Core.Persistence;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthRights;

/// <summary>
///     Contains integration tests of the cache invalidation of <see cref="IAuthRightManager" />. The default test
///     setup runs with an always-miss cache, so these tests register a real transactional cache over an in-memory store.
/// </summary>
[Collection("Auth.Database")]
public class AuthRightManagerCacheTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthRightManagerCacheTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRightManagerCacheTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that a right added to a role refreshes the cached role mappings, which requires the cached entry to
    ///     carry the tag the invalidation removes.
    /// </summary>
    [Fact(DisplayName = "GetAuthRightMappingsByRoleName_WhenARightIsAdded_ReturnsTheRefreshedRights")]
    public async Task GetAuthRightMappingsByRoleName_WhenARightIsAdded_ReturnsTheRefreshedRights_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            static sc => sc.AddScoped<ICacheTransaction>(static _ => new TransactionalCache(new CacheMock())));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthRole role;
        AuthRight rightOne;
        AuthRight rightTwo;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = "TestRole" };
            await roleManager.CreateAsync(role);
            rightOne = (await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight1" })).Value!;
            rightTwo = (await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight2" })).Value!;

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await rightManager.AddAuthRightToAuthRoleAsync(new(role.Id), rightOne.Id);
            await uow.CommitAsync();
        }

        // Act: the first read is served from the cache, the second one must not be
        IReadOnlyList<AuthRight> first = (await rightManager.GetAuthRightMappingsByRoleNameAsync(role.Name)).Value!;

        await using (await uow.BeginAsync())
        {
            await rightManager.AddAuthRightToAuthRoleAsync(new(role.Id), rightTwo.Id);
            await uow.CommitAsync();
        }

        IReadOnlyList<AuthRight> second = (await rightManager.GetAuthRightMappingsByRoleNameAsync(role.Name)).Value!;

        // Assert
        Assert.Single(first);
        Assert.Equal(2, second.Count);
    }

    /// <summary>Tests that creating a right invalidates the cached entries tagged with the rights tag.</summary>
    [Fact(DisplayName = "CreateAuthRight_InvalidatesTheTaggedCacheEntries")]
    public async Task CreateAuthRight_InvalidatesTheTaggedCacheEntries_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            static sc => sc.AddScoped<ICacheTransaction>(static _ => new TransactionalCache(new CacheMock())));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        await using (await uow.BeginAsync())
        {
            await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight1" });
            await uow.CommitAsync();
        }

        long? before = (await rightManager.GetMaxConcurrencyTokenRightsAsync()).Value;
        Assert.NotNull(before);

        // Act
        await using (await uow.BeginAsync())
        {
            await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight2" });
            await uow.CommitAsync();
        }

        // Assert: the cached maximum is only replaced when creating a right invalidates the tag
        long? after = (await rightManager.GetMaxConcurrencyTokenRightsAsync()).Value;
        Assert.True(after > before, $"Expected a newer maximum concurrency token than {before}, got {after}.");
    }

    /// <summary>
    ///     Tests that the bulk mapping repair invalidates the cached role rights: it rewrites the very table the cache is
    ///     built from, so an entry filled before the repair would keep serving rights the repair removed.
    /// </summary>
    [Fact(DisplayName = "ValidateAndUpdateAuthRightMappings_WhenAMappingBecomesObsolete_ReturnsTheRefreshedRights")]
    public async Task ValidateAndUpdateAuthRightMappings_WhenAMappingBecomesObsolete_ReturnsTheRefreshedRights_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            static sc => sc.AddScoped<ICacheTransaction>(static _ => new TransactionalCache(new CacheMock())));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleManager roleManager = scope.ServiceProvider.GetRequiredService<IAuthRoleManager>();
        IAuthRightManager rightManager = scope.ServiceProvider.GetRequiredService<IAuthRightManager>();

        AuthRole role;
        AuthRight right;
        await using (await uow.BeginAsync())
        {
            role = new() { Name = "TestRole" };
            await roleManager.CreateAsync(role);
            right = (await rightManager.CreateAuthRightAsync(new() { RightName = "TestRight1" })).Value!;

            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await rightManager.AddAuthRightToAuthRoleAsync(new(role.Id), right.Id);
            await uow.CommitAsync();
        }

        // Act: prime the cache, then drop the role right through the repository only, which leaves an obsolete mapping behind.
        Assert.Single((await rightManager.GetAuthRightMappingsByRoleNameAsync(role.Name)).Value!);

        await using (await uow.BeginAsync())
        {
            AuthRoleRight? relation = await uow.AuthRoleRights.GetByRightIdAndRoleIdAsync(
                right.Id,
                new(role.Id),
                false,
                CancellationToken.None);
            Assert.NotNull(relation);

            await uow.AuthRoleRights.RemoveAsync(relation!, CancellationToken.None);
            await uow.CommitAsync();
        }

        await using (await uow.BeginAsync())
        {
            await rightManager.ValidateAndUpdateAuthRightMappingsAsync(CancellationToken.None);
            await uow.CommitAsync();
        }

        // Assert: the obsolete mapping is only gone from the read when the repair invalidated the tagged entries.
        Assert.Empty((await rightManager.GetAuthRightMappingsByRoleNameAsync(role.Name)).Value!);
    }
}
