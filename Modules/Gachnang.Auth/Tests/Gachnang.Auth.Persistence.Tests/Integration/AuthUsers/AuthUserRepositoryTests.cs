using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Integration tests for <see cref="IAuthUserRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthUserRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthUserRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthUserRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Ensures a user can be added and retrieved by normalized username.</summary>
    [Fact(DisplayName = "AddAndGetByUserName_ShouldPersistAndReturnUser")]
    public async Task AddAndGetByUserName_ShouldPersistAndReturnUser_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserRepository repository = unitOfWork.AuthUsers;

        string userName = "jane.doe";
        string normalized = userName.ToUpperInvariant();
        AuthUser user = new()
        {
            UserName = userName,
            NormalizedUserName = normalized,
            Email = "jane@acme.com",
            NormalizedEmail = "JANE@ACME.COM",
            PhoneNumber = "+12345",
        };

        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(user);
            await unitOfWork.CommitAsync();
        }

        // Disable tenant filter to avoid filtering out the user when retrieving without tenant context
        using (unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            // Act
            AuthUser? byName = await repository.GetByUserNameAsync(normalized);
            AuthUser? byId = await repository.GetByIdAsync(user.Id);

            // Assert
            Assert.NotNull(byName);
            Assert.Equal(userName, byName!.UserName);
            Assert.NotNull(byId);
            Assert.Equal(user.Id, byId!.Id);
        }
    }

    /// <summary>Ensures paged list filtering works across username, email and phone, with tenant filter disabled for test.</summary>
    [Fact(DisplayName = "GetPagedListAsync_ShouldFilterByMultipleFields")]
    public async Task GetPagedListAsync_ShouldFilterByMultipleFields_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserRepository repository = unitOfWork.AuthUsers;

        AuthUser user = new()
        {
            UserName = "john.smith",
            NormalizedUserName = "JOHN.SMITH",
            Email = "john@widgets.io",
            NormalizedEmail = "JOHN@WIDGETS.IO",
            PhoneNumber = "+98765",
        };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(user);
            await unitOfWork.CommitAsync();
        }

        using (unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            // Act
            AuthUserRequest requestByUser = new() { UserName = "JOHN" };
            PagedResult<AuthUser> byUser = await repository.GetPagedListAsync(requestByUser);

            AuthUserRequest requestByEmail = new() { Email = "@WIDGETS" };
            PagedResult<AuthUser> byEmail = await repository.GetPagedListAsync(requestByEmail);

            AuthUserRequest requestByPhone = new() { PhoneNumber = "+987" };
            PagedResult<AuthUser> byPhone = await repository.GetPagedListAsync(requestByPhone);

            // Assert
            Assert.True(byUser.TotalCount >= 1);
            Assert.True(byEmail.TotalCount >= 1);
            Assert.True(byPhone.TotalCount >= 1);
        }
    }

    /// <summary>Ensures GetMaxConcurrencyTokenAsync returns a value after insertion.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert")]
    public async Task GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserRepository repository = unitOfWork.AuthUsers;

        AuthUser user = new()
        {
            UserName = "mary",
            NormalizedUserName = "MARY",
            Email = "mary@example.com",
            NormalizedEmail = "MARY@EXAMPLE.COM",
        };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(user);
            await unitOfWork.CommitAsync();
        }

        using (unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            // Act
            long? max = await repository.GetMaxConcurrencyTokenAsync();

            // Assert
            Assert.True(max >= user.ConcurrencyToken);
        }
    }

    /// <summary>Ensures history endpoints return entries after a change.</summary>
    [Fact(DisplayName = "Histories_ShouldReturnEntries_AfterInsert")]
    public async Task Histories_ShouldReturnEntries_AfterInsert_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthUserRepository repository = unitOfWork.AuthUsers;

        AuthUser user = new()
        {
            UserName = "sarah",
            NormalizedUserName = "SARAH",
            Email = "sarah@example.com",
            NormalizedEmail = "SARAH@EXAMPLE.COM",
        };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(user);
            await unitOfWork.CommitAsync();
        }

        using (unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            // Act
            PagedResult<IHistoryEntry<Guid>> all = await repository.GetHistoriesAsync();
            PagedResult<IHistoryEntry<Guid>> byId = await repository.GetHistoriesByIdAsync(user.Id);

            // Assert
            Assert.True(all.TotalCount >= 1);
            Assert.True(byId.TotalCount >= 1);
        }
    }
}