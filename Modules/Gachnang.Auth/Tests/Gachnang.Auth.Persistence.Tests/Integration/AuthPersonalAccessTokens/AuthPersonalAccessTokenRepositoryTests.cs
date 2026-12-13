using Gachnang.Auth.AuthPersonalAccessTokens;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthPersonalAccessTokens;

/// <summary>Integration tests for <see cref="IAuthPersonalAccessTokenRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthPersonalAccessTokenRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthPersonalAccessTokenRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthPersonalAccessTokenRepositoryTests(MsSqlTestContainerFixture db)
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
            UserName = name,
            NormalizedUserName = name.ToUpperInvariant(),
            Email = name + "@example.com",
            NormalizedEmail = (name + "@example.com").ToUpperInvariant(),
        };
    }

    /// <summary>
    ///     Tests that personal access tokens can be retrieved by user ID and that the maximum concurrency token is
    ///     returned correctly.
    /// </summary>
    [Fact(DisplayName = "GetByUserIdAsync_And_MaxConcurrency_ShouldWork")]
    public async Task GetByUserIdAsync_And_MaxConcurrency_ShouldWork_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthPersonalAccessTokenRepository repo = uow.AuthPersonalAccessTokens;
        IAuthUserRepository userRepo = uow.AuthUsers;

        AuthUser user = CreateUser("pat");
        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await uow.CommitAsync();
        }

        AuthPersonalAccessToken token = new()
        {
            AuthUserId = user.Id, TokenName = "CI", Token = "HASH", Expiration = DateTimeOffset.UtcNow.AddDays(1),
        };
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(token);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            IReadOnlyList<AuthPersonalAccessToken> byUser = await repo.GetByUserIdAsync(user.Id);
            long? max = await repo.GetMaxConcurrencyTokenAsync();
            Assert.Single(byUser);
            Assert.True(max > 0);
        }
    }
}
