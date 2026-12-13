using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Gachnang.Core.Contexts;

/// <summary>Health check for DbContext.</summary>
/// <typeparam name="TDbContext">The type of the <see cref="DbContext" /> to check its health.</typeparam>
internal sealed class DbContextHealthCheck<TDbContext> : IHealthCheck, IDisposable
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>Initializes a new instance of <see cref="DbContextHealthCheck{TDbContext}" />.</summary>
    public DbContextHealthCheck(IServiceScopeFactory serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory;
    }

    /// <inheritdoc />
    public void Dispose() { }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
        TDbContext dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        return await IsHealthyByDatabaseAsync(dbContext, cancellationToken);
    }

    /// <summary>Checks the health of the database.
    ///     <para>Contains the actual implementation of the health check.</para>
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static async Task<HealthCheckResult> IsHealthyByDatabaseAsync(
        TDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        try
        {
            bool connectionIsHealthy = await dbContext.Database.CanConnectAsync(cancellationToken);
            if (!connectionIsHealthy)
            {
                return HealthCheckResult.Unhealthy("Database connection is unhealthy");
            }

            bool anyPendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
            return anyPendingMigrations
                ? HealthCheckResult.Degraded("Database has pending migrations")
                : HealthCheckResult.Healthy("Database is reachable and has no pending migrations");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database health-test has encountered critical exception", ex);
        }
    }
}
