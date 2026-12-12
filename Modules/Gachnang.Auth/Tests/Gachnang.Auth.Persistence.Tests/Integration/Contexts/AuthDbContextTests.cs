using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Testcontainers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.Contexts;

/// <summary>Unit tests for <see cref="AuthDbContext" />.</summary>
[Collection("Auth.Database")]
public class AuthDbContextTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthDbContextTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthDbContextTests(MsSqlTestContainerFixture db)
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

    /// <summary>Ensures that model contains expected entities and DbSets are accessible.</summary>
    [Fact(DisplayName = "Model_ShouldContainAuthUserEntity")]
    public async Task Model_ShouldContainAuthUserEntity_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        // Assert
        Assert.NotNull(context.AuthUsers);
        Assert.NotNull(context.Model.FindEntityType(typeof(AuthUser)));
    }

    /// <summary>Verifies the EF Core model default schema is set to "Auth".</summary>
    [Fact(DisplayName = "Model_ShouldUseAuthSchema")]
    public async Task Model_ShouldUseAuthSchema_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        // Act
        string? defaultSchema = context.Model.GetDefaultSchema();

        // Assert
        Assert.Equal(AuthDbContext.Schema, defaultSchema);
    }
}
