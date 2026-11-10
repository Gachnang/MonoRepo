using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthRights;

/// <summary>Integration tests for <see cref="IAuthRightRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthRightRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthRightRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRightRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Ensures a right can be added and retrieved by normalized name.</summary>
    [Fact(DisplayName = "AddAndGetByRightName_ShouldPersistAndReturnRight")]
    public async Task AddAndGetByRightName_ShouldPersistAndReturnRight_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightRepository repository = unitOfWork.AuthRights;

        string rightName = "ManageUsers";
        string normalized = rightName.ToUpperInvariant();
        AuthRight right = new() { RightName = rightName, NormalizedRightName = normalized };

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(right);
            await unitOfWork.CommitAsync();
        }

        AuthRight? byName = await repository.GetByRightNameAsync(normalized);
        AuthRight? byId = await repository.GetByIdAsync(right.Id);

        // Assert
        Assert.NotNull(byName);
        Assert.Equal(rightName, byName!.RightName);
        Assert.NotNull(byId);
        Assert.Equal(right.Id, byId!.Id);
    }

    /// <summary>Ensures the paged list filter by right name returns expected results.</summary>
    [Fact(DisplayName = "GetPagedListAsync_ShouldFilterByRightName")]
    public async Task GetPagedListAsync_ShouldFilterByRightName_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightRepository repository = unitOfWork.AuthRights;

        string rightName = "ViewAudit";
        string normalized = rightName.ToUpperInvariant();
        AuthRight right = new() { RightName = rightName, NormalizedRightName = normalized };

        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(right);
            await unitOfWork.CommitAsync();
        }

        // Act
        AuthRightRequest request = new() { RightName = "VIEW" };
        PagedResult<AuthRight> result = await repository.GetPagedListAsync(request);

        // Assert
        Assert.True(result.TotalCount >= 1);
        Assert.Contains(result.Data, x => x.NormalizedRightName.Contains("VIEW"));
    }

    /// <summary>Ensures excluded right id is respected when searching by name.</summary>
    [Fact(DisplayName = "GetByRightNameAsync_ShouldExcludeProvidedId")]
    public async Task GetByRightNameAsync_ShouldExcludeProvidedId_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightRepository repository = unitOfWork.AuthRights;

        AuthRight right = new() { RightName = "Admin", NormalizedRightName = "ADMIN" };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(right);
            await unitOfWork.CommitAsync();
        }

        // Act
        AuthRight? shouldBeNull = await repository.GetByRightNameAsync("ADMIN", right.Id);
        AuthRight? shouldBeFound = await repository.GetByRightNameAsync("ADMIN");

        // Assert
        Assert.Null(shouldBeNull);
        Assert.NotNull(shouldBeFound);
    }

    /// <summary>Ensures GetMaxConcurrencyTokenAsync returns a value after insertion.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert")]
    public async Task GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightRepository repository = unitOfWork.AuthRights;

        AuthRight right = new() { RightName = "Test", NormalizedRightName = "TEST" };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(right);
            await unitOfWork.CommitAsync();
        }

        // Act
        long? max = await repository.GetMaxConcurrencyTokenAsync();

        // Assert
        Assert.True(max >= right.ConcurrencyToken);
    }

    /// <summary>Ensures history endpoints return entries after a change.</summary>
    [Fact(DisplayName = "Histories_ShouldReturnEntries_AfterInsert")]
    public async Task Histories_ShouldReturnEntries_AfterInsert_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightRepository repository = unitOfWork.AuthRights;

        AuthRight right = new() { RightName = "LogView", NormalizedRightName = "LOGVIEW" };
        await using (await unitOfWork.BeginAsync())
        {
            await repository.AddAsync(right);
            await unitOfWork.CommitAsync();
        }

        // Act
        PagedResult<IHistoryEntry<AuthRightId>> all = await repository.GetHistoriesAsync();
        PagedResult<IHistoryEntry<AuthRightId>> byId = await repository.GetHistoriesByIdAsync(right.Id);

        // Assert
        Assert.True(all.TotalCount >= 1);
        Assert.True(byId.TotalCount >= 1);
    }
}