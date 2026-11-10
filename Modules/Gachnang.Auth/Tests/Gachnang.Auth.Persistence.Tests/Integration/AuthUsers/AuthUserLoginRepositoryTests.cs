using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Integration tests for <see cref="IAuthUserLoginRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthUserLoginRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthUserLoginRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthUserLoginRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Tests that user logins can be retrieved by user ID.</summary>
    [Fact(DisplayName = "GetByUserIdAsync_ShouldReturnLogins_ForUser")]
    public async Task GetByUserIdAsync_ShouldReturnLogins_ForUser_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserLoginRepository repo = uow.AuthUserLogins;
        IAuthUserRepository userRepo = uow.AuthUsers;

        AuthUser user = CreateUser("dave");
        AuthUserLogin login = new() { UserId = user.Id, LoginProvider = "Local", ProviderKey = "dave" };

        await using (await uow.BeginAsync())
        {
            await userRepo.AddAsync(user);
            await repo.AddAsync(login);
            await uow.CommitAsync();
        }

        using (uow.DatabaseFilters.OwnedByTenant.Disable())
        {
            IReadOnlyList<AuthUserLogin> list = await repo.GetByUserIdAsync(user.Id);
            Assert.Contains(
                list,
                l => l.LoginProvider.Equals("Local", StringComparison.Ordinal) &&
                     l.ProviderKey.Equals("dave", StringComparison.Ordinal));
        }
    }
}