using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Gachnang.Core.Contexts;

/// <summary>Defines a background service that migrates a <see cref="DbContext" />.</summary>
/// <typeparam name="TDbContext">The type of the <see cref="DbContext" /> to migrate.</typeparam>
internal sealed class DbContextMigrator<TDbContext> : IHostedService, IDisposable
    where TDbContext : DbContext
{
    private readonly ActivitySource _activitySource;

    /// <summary>Initializes a new instance of the <see cref="DbContextMigrator{TdbContext}" /> class.</summary>
    public DbContextMigrator(IServiceScopeFactory serviceScopeFactory)
    {
        ServiceScopeFactory = serviceScopeFactory;
        _activitySource = new(nameof(Gachnang));
    }

    /// <summary>Gets the <see cref="IServiceScopeFactory" /> to create a new <see cref="IServiceScope" />.</summary>
    private IServiceScopeFactory ServiceScopeFactory { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _activitySource.Dispose();
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        string dbContextTypeName = typeof(TDbContext).Name;
        using Activity? activity = _activitySource.StartActivity(
            $"{nameof(DbContextMigrator<TDbContext>)} with {dbContextTypeName}");

        await using AsyncServiceScope serviceScope = ServiceScopeFactory.CreateAsyncScope();
        TDbContext dbContext = serviceScope.ServiceProvider.GetRequiredService<TDbContext>();

        DbContextMigrationOption options
            = serviceScope.ServiceProvider.GetService<IOptions<DbContextMigrationOption>>()?.Value ??
            new DbContextMigrationOption();
        ILogger<DbContextMigrator<TDbContext>>? logger
            = serviceScope.ServiceProvider.GetService<ILogger<DbContextMigrator<TDbContext>>>();

        if (!options.MigrateOnStartup)
        {
            logger?.LogInformation(
                "Migration of DbContext {DbContextTypeName} skipped: MigrateOnStartup is disabled",
                dbContextTypeName);

            return;
        }

        await MigrateDatabaseAsync(dbContext, dbContextTypeName, options, activity, logger, cancellationToken);
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage(Justification = "Does nothing, we don't have any background tasks")]
    public Task StopAsync(CancellationToken cancellationToken)
    {
        // we don't need to do anything here because we don't have any background tasks
        return Task.CompletedTask;
    }

    /// <summary>Handles the migration of a database context with retry logic in case of failures.</summary>
    /// <param name="dbContext">Represents the database context to be migrated.</param>
    /// <param name="dbContextTypeName">The type name of the database context for logging purposes.</param>
    /// <param name="options">Contains options that dictate the behavior of the migration process.</param>
    /// <param name="activity">The current activity to log events.</param>
    /// <param name="logger">Used for logging information and errors during the migration process.</param>
    /// <param name="cancellationToken">Allows the operation to be canceled if needed.</param>
#pragma warning disable MA0051 // Method is too long. Reason: We need to keep the method together to make it easier to read.
    private static async Task MigrateDatabaseAsync(
#pragma warning restore MA0051
        TDbContext dbContext,
        string dbContextTypeName,
        DbContextMigrationOption options,
        Activity? activity,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        bool successful = false;
        int attempt = 0;
        List<string>? pendingMigrations = null;

        while (!successful && !cancellationToken.IsCancellationRequested)
        {
            activity?.AddEvent(
                new($"{nameof(MigrateDatabaseAsync)} attempt {(attempt + 1).ToString(CultureInfo.InvariantCulture)}"));

            try
            {
                // we need to get the pending migrations each time because the list of pending migrations can change when another instance of the application has already migrated the database
                pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

                if (pendingMigrations.Count == 0)
                {
                    logger?.LogInformation(
                        "Migration of DbContext {DbContextTypeName} skipped: no pending migrations",
                        dbContextTypeName);

                    successful = true;
                    return;
                }

                logger?.LogInformation(
                    "Migration of DbContext {DbContextTypeName} started: {DbContextMigrationsCount} migrations are pending",
                    dbContextTypeName,
                    pendingMigrations.Count);

                await dbContext.Database.MigrateAsync(cancellationToken);
                successful = true;
            }
            catch (Exception ex)
            {
                if (ex is InvalidOperationException iex &&
                    iex.Message.Contains("PendingModelChanges", StringComparison.OrdinalIgnoreCase))
                {
                    // Add additional information to the log-message describing the model-differences
                    try
                    {
                        IReadOnlyList<MigrationOperation> differences = dbContext.Database.GetModelDifferences();

                        logger?.LogWarning(
                            "Migration of DbContext {DbContextTypeName} failed: there are pending model changes:\n{DbContextPendingModelChanges}",
                            dbContextTypeName,
                            " - " + string.Join("\n - ", differences.Select(d => d.ToDescription())));
                    }
                    catch
                    {
                        // ignore, we just failed to add additional information
                    }
                }

                if (!options.RetryMigration)
                {
                    logger?.LogError(
                        ex,
                        "An error occurred while migrating the DbContext {DbContextTypeName}. Retry is disabled",
                        dbContextTypeName);
                    return;
                }

                attempt++;
                logger?.LogError(
                    ex,
                    "An error occurred while migrating the DbContext {DbContextTypeName}. Retry attempt {AttemptCount}",
                    dbContextTypeName,
                    attempt);

                if (options.RetryMigrationInSeconds > 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(options.RetryMigrationInSeconds), cancellationToken);
                }
            }
        }

        logger?.LogInformation(
            "Migration of DbContext {DbContextTypeName} successful: {DbContextMigrationsCount} migrations got applied",
            dbContextTypeName,
            pendingMigrations?.Count ?? 0);
    }
}
