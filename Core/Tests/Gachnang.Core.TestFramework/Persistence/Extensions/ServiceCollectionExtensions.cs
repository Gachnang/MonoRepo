using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Gachnang.Core.Contexts;
using Gachnang.Core.Extensions;

// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library

namespace Gachnang.Core.Persistence.Extensions;

/// <summary>Extension methods for <see cref="IServiceCollection" />.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds a new <see cref="DbContext" /> for testing purposes.
    ///     <para>
    ///         Replaces the existing <see cref="DbContext" /> with the same type but using another database based on
    ///         <paramref name="databaseScopeName" />. Make sure to call <c>DbContext.Database.EnsureCreated</c> before using
    ///         the database and <c>DbContext.Database.EnsureDeleted</c> after using it.
    ///     </para>
    /// </summary>
    /// <typeparam name="TDbContext">The type of the <see cref="DbContext" />.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="databaseScopeName">
    ///     The name of the database scope. This allows the scope of the database to be controlled
    ///     independently of the context, allowing integration tests to use same database.
    ///     <para>When not provided, a new GUID is generated, allowing tests to use different databases.</para>
    /// </param>
    /// <param name="dbContextBuilderConfigure">An optional action to configure the <see cref="DbContextOptionsBuilder" />.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddDbContextForTesting<TDbContext>(
        this IServiceCollection serviceCollection,
        string? databaseScopeName = null,
        Action<DbContextOptionsBuilder>? dbContextBuilderConfigure = null)
        where TDbContext : GachnangDbContext
    {
        // remove old one if exists
        serviceCollection.RemoveAll<DbContextOptions<TDbContext>>();
        serviceCollection.RemoveAll<TDbContext>();

        // create connection string
        string connectionString = serviceCollection.GetConfiguration().GetConnectionString("DefaultConnection") ??
                                  throw new InvalidOperationException(
                                      "Connection string 'DefaultConnection' not found.");

        // add new dbContext
        // No EnableRetryOnFailure: tests stop the server on purpose and expect the failure to surface immediately.
        serviceCollection.AddGachnangDbContext<TDbContext>(options =>
        {
            options
                .UseSqlServer(
                    connectionString,
                    sqlOptions => sqlOptions.MigrationsAssembly(typeof(TDbContext).Assembly.FullName))
                .EnableSensitiveDataLogging();

            dbContextBuilderConfigure?.Invoke(options);
        });

        return serviceCollection;
    }
}