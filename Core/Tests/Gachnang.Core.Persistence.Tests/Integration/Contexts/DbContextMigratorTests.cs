using System.Globalization;
using Gachnang.Core.Contexts;
using Gachnang.Core.Data;
using Gachnang.Core.Extensions;
using Gachnang.Core.Logger;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Integration.Contexts;

/// <summary>Tests usage of DbContext migrator.</summary>
[Collection("Database")]
public class DbContextMigratorTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="DbContextMigratorTests" /> class.</summary>
    /// <param name="db">The shared MS-SQL container fixture for SQL Server test container.</param>
    public DbContextMigratorTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    private async Task<ServiceProvider> GetServiceProviderAsync(DbContextMigrationOption migrationOption)
    {
        // every test gets its own not yet migrated database on the shared instance
        return await GlobalSetup.GetServiceProviderAsync(
            await _db.CreateDatabaseAsync(),
            sc => sc.AddFakeLogger(
                minLogLevelPerCategory: new(StringComparer.Ordinal)
                {
                    { typeof(DbContextMigrator<TestDbContext>).FullName!, LogLevel.Trace },
                }),
            dic =>
            {
                dic.Add(
                    $"{nameof(DbContextMigrationOption)}:{nameof(DbContextMigrationOption.MigrateOnStartup)}",
                    migrationOption.MigrateOnStartup.ToString());

                dic.Add(
                    $"{nameof(DbContextMigrationOption)}:{nameof(DbContextMigrationOption.RetryMigration)}",
                    migrationOption.RetryMigration.ToString());

                dic.Add(
                    $"{nameof(DbContextMigrationOption)}:{nameof(DbContextMigrationOption.RetryMigrationInSeconds)}",
                    migrationOption.RetryMigrationInSeconds.ToString(CultureInfo.InvariantCulture));
            },
            false);
    }

    /// <summary>Tests that the database migration does not occur when MigrateOnStartup is set to false.</summary>
    [Fact(DisplayName = "MigrateDatabaseAsync_WhenMigrateOnStartupIsFalse_ShouldNotMigrate")]
    public async Task MigrateDatabaseAsync_WhenMigrateOnStartupIsFalse_ShouldNotMigrate_Async()
    {
        // Arrange
        DbContextMigrationOption migrationOption = new() { MigrateOnStartup = false };
        await using ServiceProvider serviceProvider = await GetServiceProviderAsync(migrationOption);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        TestDbContext testDbContext = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        DbContextMigrator<TestDbContext> dbContextMigrator
            = scope.ServiceProvider.GetRequiredService<DbContextMigrator<TestDbContext>>();

        // Act
        await dbContextMigrator.StartAsync(CancellationToken.None);

        // Assert
        FakeLoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = loggerFactory.Logs.ToList();

        List<string> pendingMigrations = (await testDbContext.Database.GetPendingMigrationsAsync()).ToList();

        Assert.True(pendingMigrations.Count > 0);
        Assert.Single(logs);

        Assert.Equal(LogLevel.Information, logs[0].LogLevel);
        Assert.Equal("Migration of DbContext TestDbContext skipped: MigrateOnStartup is disabled", logs[0].Message);
    }

    /// <summary>Tests the migration of a database when the MigrateOnStartup option is enabled.</summary>
    [Fact(DisplayName = "MigrateDatabaseAsync_WhenMigrateOnStartupIsTrue_ShouldMigrate")]
    public async Task MigrateDatabaseAsync_WhenMigrateOnStartupIsTrue_ShouldMigrate_Async()
    {
        // Arrange
        DbContextMigrationOption migrationOption = new() { MigrateOnStartup = true };
        await using ServiceProvider serviceProvider = await GetServiceProviderAsync(migrationOption);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        TestDbContext testDbContext = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        DbContextMigrator<TestDbContext> dbContextMigrator
            = scope.ServiceProvider.GetRequiredService<DbContextMigrator<TestDbContext>>();

        List<string> pendingMigrationsBefore = (await testDbContext.Database.GetPendingMigrationsAsync()).ToList();

        // Act
        using (CancellationTokenSource cancellationTokenSource = new())
        {
            cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(10));
            await dbContextMigrator.StartAsync(cancellationTokenSource.Token);
        }

        // Assert
        FakeLoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = loggerFactory.Logs.ToList();

        List<string> pendingMigrationsAfter = (await testDbContext.Database.GetPendingMigrationsAsync()).ToList();

        Assert.True(pendingMigrationsBefore.Count > 0);
        Assert.Empty(pendingMigrationsAfter);
        Assert.Equal(2, logs.Count);

        Assert.Equal(LogLevel.Information, logs[0].LogLevel);
        Assert.Equal(
            $"Migration of DbContext TestDbContext started: {pendingMigrationsBefore.Count} migrations are pending",
            logs[0].Message);

        Assert.Equal(LogLevel.Information, logs[1].LogLevel);
        Assert.Equal(
            $"Migration of DbContext TestDbContext successful: {pendingMigrationsBefore.Count} migrations got applied",
            logs[1].Message);
    }

    /// <summary>Tests the migration of a database if it retries.</summary>
    [Fact(DisplayName = "MigrateDatabaseAsync_WhenMigrateOnStartupIsTrueAndRetryMigrationIsTrue_ShouldMigrate")]
    public async Task MigrateDatabaseAsync_WhenMigrateOnStartupIsTrueAndRetryMigrationIsTrue_ShouldMigrate_Async()
    {
        // Arrange
        DbContextMigrationOption migrationOption = new()
        {
            MigrateOnStartup = true, RetryMigration = true, RetryMigrationInSeconds = 1,
        };
        await using ServiceProvider serviceProvider = await GetServiceProviderAsync(migrationOption);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        TestDbContext testDbContext = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        DbContextMigrator<TestDbContext> dbContextMigrator
            = scope.ServiceProvider.GetRequiredService<DbContextMigrator<TestDbContext>>();
        List<string> pendingMigrationsBefore = (await testDbContext.Database.GetPendingMigrationsAsync()).ToList();

        // Act
        await testDbContext.Database.EnsureCreatedAsync(CancellationToken.None);

        using CancellationTokenSource cts = new();
        cts.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using CancellationTokenSource cancellationTokenSource = new();
            cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(10));
            await dbContextMigrator.StartAsync(cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
            // Ignore, it will retry until migration works or the token is cancelled
        }

        // Assert
        FakeLoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = loggerFactory.Logs.ToList();

        Assert.True(pendingMigrationsBefore.Count > 0);
        Assert.True(logs.Count > 1);

        Assert.Equal(LogLevel.Information, logs[0].LogLevel);
        Assert.Equal(
            $"Migration of DbContext TestDbContext started: {pendingMigrationsBefore.Count} migrations are pending",
            logs[0].Message);

        for (int i = 1; i < logs.Count - 1; i += 2)
        {
            Assert.Equal(LogLevel.Error, logs[i].LogLevel);
            Assert.Equal(
                $"An error occurred while migrating the DbContext TestDbContext. Retry attempt {(i / 2) + 1}",
                logs[i].Message);
        }
    }

    /// <summary>Tests the migration of a database if it does not retry.</summary>
    [Fact(DisplayName = "MigrateDatabaseAsync_WhenMigrateOnStartupIsTrueAndRetryMigrationIsFalse_ShouldNotRetry")]
    public async Task MigrateDatabaseAsync_WhenMigrateOnStartupIsTrueAndRetryMigrationIsFalse_ShouldMigrate_Async()
    {
        // Arrange
        DbContextMigrationOption migrationOption = new() { MigrateOnStartup = true, RetryMigration = false };
        await using ServiceProvider serviceProvider = await GetServiceProviderAsync(migrationOption);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        TestDbContext testDbContext = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        DbContextMigrator<TestDbContext> dbContextMigrator
            = scope.ServiceProvider.GetRequiredService<DbContextMigrator<TestDbContext>>();
        List<string> pendingMigrationsBefore = (await testDbContext.Database.GetPendingMigrationsAsync()).ToList();

        // Act
        await testDbContext.Database.EnsureCreatedAsync(CancellationToken.None);
        using CancellationTokenSource cts = new();
        cts.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using (CancellationTokenSource cancellationTokenSource = new())
            {
                cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(10));
                await dbContextMigrator.StartAsync(cancellationTokenSource.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore, it will retry until migration works or the token is cancelled
        }

        // Assert
        FakeLoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = loggerFactory.Logs.ToList();

        Assert.True(pendingMigrationsBefore.Count > 0);
        Assert.Equal(2, logs.Count);

        Assert.Equal(LogLevel.Information, logs[0].LogLevel);
        Assert.Equal(
            $"Migration of DbContext TestDbContext started: {pendingMigrationsBefore.Count} migrations are pending",
            logs[0].Message);
        Assert.Equal(LogLevel.Error, logs[1].LogLevel);
        Assert.Equal(
            "An error occurred while migrating the DbContext TestDbContext. Retry is disabled",
            logs[1].Message);
    }

    /// <summary>Tests that when there are no pending migrations, the database migration is skipped.</summary>
    [Fact(DisplayName = "MigrateDatabaseAsync_WhenNoPendingMigrations_ShouldNotMigrate")]
    public async Task MigrateDatabaseAsync_WhenMigrateOnStartupIsTrue_NoPendingMigrations_ShouldNotMigrate_Async()
    {
        // Arrange
        DbContextMigrationOption migrationOption = new() { MigrateOnStartup = true, RetryMigration = false };
        await using ServiceProvider serviceProvider = await GetServiceProviderAsync(migrationOption);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        TestDbContext testDbContext = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        DbContextMigrator<TestDbContext> dbContextMigrator
            = scope.ServiceProvider.GetRequiredService<DbContextMigrator<TestDbContext>>();

        // Act
        await testDbContext.Database.MigrateAsync();
        await dbContextMigrator.StartAsync(CancellationToken.None);

        // Assert
        FakeLoggerFactory loggerFactory = scope.ServiceProvider.GetRequiredService<FakeLoggerFactory>();
        List<FakeLoggerLog> logs = loggerFactory.Logs.ToList();

        Assert.Single(logs);
        Assert.Equal(LogLevel.Information, logs[0].LogLevel);
        Assert.Equal("Migration of DbContext TestDbContext skipped: no pending migrations", logs[0].Message);
    }
}
