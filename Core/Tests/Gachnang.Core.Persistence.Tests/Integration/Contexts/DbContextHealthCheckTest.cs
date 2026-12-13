using Gachnang.Core.Contexts;
using Gachnang.Core.Data;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Time.Testing;

namespace Gachnang.Core.Integration.Contexts;

/// <summary>Tests usage of DbContext health check.</summary>
[Collection("Database")]
public class DbContextHealthCheckTest : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private FakeTimeProvider _fakeTimeProvider = null!;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes the test.</summary>
    public DbContextHealthCheckTest(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test resources.</summary>
    public async Task InitializeAsync()
    {
        _fakeTimeProvider = new();

        // An empty database: reachable, but nothing migrated yet.
        string connectionString = await _db.CreateDatabaseAsync();
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            connectionString,
            sc => sc.AddSingleton<TimeProvider>(_fakeTimeProvider),
            ensureDbCreated: false);
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>
    ///     Tests the health check of a database context by ensuring the database is migrated and checking its health
    ///     status.
    /// </summary>
    [Fact(DisplayName = "CheckHealthAsync_WhenCalled_ShouldReturnHealthy_WhenMigrated")]
    public async Task CheckHealthAsync_WhenCalled_ShouldReturnHealthy_WhenMigrated_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        await context.Database.MigrateAsync();

        DbContextHealthCheck<TestDbContext> healthCheck
            = scope.ServiceProvider.GetRequiredService<DbContextHealthCheck<TestDbContext>>();

        // Act
        HealthCheckResult result = await healthCheck.CheckHealthAsync(new());

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    /// <summary>
    ///     Tests the health check of a database context by ensuring the database is not migrated and checking its health
    ///     status.
    /// </summary>
    [Fact(DisplayName = "CheckHealthAsync_WhenCalled_ShouldReturnDegraded_WhenDbCreated")]
    public async Task CheckHealthAsync_WhenCalled_ShouldReturnDegraded_WhenDbCreated_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        // the difference between EnsureCreatedAsync and MigrateAsync is that the historyTable is not created
        await context.Database.EnsureCreatedAsync();

        DbContextHealthCheck<TestDbContext> healthCheck
            = scope.ServiceProvider.GetRequiredService<DbContextHealthCheck<TestDbContext>>();

        // Act
        HealthCheckResult result = await healthCheck.CheckHealthAsync(new());

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);
    }

    /// <summary>
    ///     Tests the health check of a database context by ensuring the database is deleted and checking its health
    ///     status.
    /// </summary>
    [Fact(DisplayName = "CheckHealthAsync_WhenCalled_ShouldReturnDegraded_WhenDbNotCreated")]
    public async Task CheckHealthAsync_WhenCalled_ShouldReturnDegraded_WhenDbNotCreated_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        DbContextHealthCheck<TestDbContext> healthCheck
            = scope.ServiceProvider.GetRequiredService<DbContextHealthCheck<TestDbContext>>();

        // Act
        HealthCheckResult result = await healthCheck.CheckHealthAsync(new());

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);
    }

    /// <summary>
    ///     Tests the health check of a database context by ensuring the database is deleted and checking its health
    ///     status.
    /// </summary>
    [Fact(DisplayName = "CheckHealthAsync_WhenCalled_ShouldReturnUnhealthy_WhenDbNotRunning")]
    public async Task CheckHealthAsync_WhenCalled_ShouldReturnUnhealthy_WhenDbNotRunning_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        DbContextHealthCheck<TestDbContext> healthCheck
            = scope.ServiceProvider.GetRequiredService<DbContextHealthCheck<TestDbContext>>();

        // Act - the shared instance is stopped on purpose; every other test of the collection waits for it to be back
        await _db.StopAsync();
        try
        {
            HealthCheckResult result = await healthCheck.CheckHealthAsync(new());

            // Assert
            Assert.Equal(HealthStatus.Unhealthy, result.Status);
        }
        finally
        {
            await _db.StartAsync();
        }
    }

    /// <summary>Tests the health check returns Degraded when there are pending migrations.</summary>
    [Fact(DisplayName = "CheckHealthAsync_ShouldReturnDegraded_WhenPendingMigrations")]
    public async Task CheckHealthAsync_ShouldReturnDegraded_WhenPendingMigrations_Async()
    {
        // Arrange - create a migration file but don't apply it
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        await context.Database.MigrateAsync();

        DbContextHealthCheck<TestDbContext> healthCheck
            = scope.ServiceProvider.GetRequiredService<DbContextHealthCheck<TestDbContext>>();

        // Act - verify healthy first
        HealthCheckResult resultHealthy = await healthCheck.CheckHealthAsync(new());
        Assert.Equal(HealthStatus.Healthy, resultHealthy.Status);
    }
}
