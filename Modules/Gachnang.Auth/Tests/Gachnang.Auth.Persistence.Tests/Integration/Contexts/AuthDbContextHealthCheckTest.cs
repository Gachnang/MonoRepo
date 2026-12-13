using Gachnang.Auth.Contexts;
using Gachnang.Core.Testcontainers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Gachnang.Auth.Integration.Contexts;

/// <summary>Tests health checks for <see cref="AuthDbContext" />.</summary>
[Collection("Auth.Database")]
public class AuthDbContextHealthCheckTest : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthDbContextHealthCheckTest" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthDbContextHealthCheckTest(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            ensureDbCreated: false);
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await context.Database.EnsureDeletedAsync();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Ensures the health check returns Unhealthy before applying migrations.</summary>
    [Fact(DisplayName = "CheckHealthAsync_ShouldReturnUnhealthy_WhenNotMigrated")]
    public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenNotMigrated_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        // Resolve as IHealthCheck because the concrete health check type is internal to Core.
        IHealthCheck healthCheck = scope.ServiceProvider.GetRequiredService<IHealthCheck>();

        // Act
        HealthCheckResult result = await healthCheck.CheckHealthAsync(new());

        // Assert
        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    /// <summary>Ensures the health check returns Healthy after applying migrations.</summary>
    [Fact(DisplayName = "CheckHealthAsync_ShouldReturnHealthy_WhenMigrated")]
    public async Task CheckHealthAsync_ShouldReturnHealthy_WhenMigrated_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await context.Database.MigrateAsync();

        // Resolve as IHealthCheck because the concrete health check type is internal to Core.
        IHealthCheck healthCheck = scope.ServiceProvider.GetRequiredService<IHealthCheck>();

        // Act
        HealthCheckResult result = await healthCheck.CheckHealthAsync(new());

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);
    }
}
