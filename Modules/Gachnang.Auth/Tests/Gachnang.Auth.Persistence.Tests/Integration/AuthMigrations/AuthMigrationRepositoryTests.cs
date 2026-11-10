using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthMigrations;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Testcontainers;

namespace Gachnang.Auth.Integration.AuthMigrations;

/// <summary>Integration tests for <see cref="IAuthMigrationRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthMigrationRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthMigrationRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthMigrationRepositoryTests(MsSqlTestContainerFixture db)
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

    /// <summary>Tests that the maximum concurrency token is returned correctly after inserting a migration.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert")]
    public async Task GetMaxConcurrencyTokenAsync_ShouldReturnValue_AfterInsert_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthMigrationRepository repo = uow.AuthMigrations;

        AuthMigration m1 = new() { MigrationName = "SeedRights" };
        await using (await uow.BeginAsync())
        {
            await repo.AddAsync(m1);
            await uow.CommitAsync();
        }

        long? max = await repo.GetMaxConcurrencyTokenAsync();
        Assert.NotNull(max);
        Assert.True(max!.Value >= m1.ConcurrencyToken);
    }
}