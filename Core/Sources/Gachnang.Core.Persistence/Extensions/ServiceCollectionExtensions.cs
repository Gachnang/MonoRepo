using Gachnang.Core.Contexts;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Extensions;

/// <summary>Provides extension methods for <see cref="IServiceCollection" />.</summary>
public static class ServiceCollectionExtensions
{
    private static Action<DbContextOptionsBuilder> OptionsAction(Action<DbContextOptionsBuilder>? optionsAction = null)
    {
        return optionsBuilder =>
        {
            optionsBuilder.AddInterceptors(ConcurrencyTokenBigIntInterceptor.Instance);
            optionsAction?.Invoke(optionsBuilder);
        };
    }

    /// <summary>
    ///     Registers the <see cref="GachnangDbContext" /> of type <typeparamref name="TDbContext" /> with the specified
    ///     options.
    ///     <para>
    ///         Also calls <see cref="AddDbContextMigrator{TDbContext}(IServiceCollection)" /> and
    ///         <see cref="AddDbContextHealthCheck{TDbContext}(IServiceCollection)" />.
    ///     </para>
    /// </summary>
    /// <inheritdoc
    ///     cref="EntityFrameworkServiceCollectionExtensions.AddDbContext{TContext}(IServiceCollection, Action{DbContextOptionsBuilder}, ServiceLifetime, ServiceLifetime)" />
    public static IServiceCollection AddGachnangDbContext<TDbContext, TDatabaseFilters, TDatabaseTriggers>(
        this IServiceCollection serviceCollection,
        Action<DbContextOptionsBuilder>? optionsAction = null,
        ServiceLifetime contextLifetime = ServiceLifetime.Scoped)
        where TDbContext : GachnangDbContext<TDatabaseFilters, TDatabaseTriggers>
        where TDatabaseFilters : class, IDatabaseFilters
        where TDatabaseTriggers : class, IDatabaseTriggers
    {
        return serviceCollection
            .AddDbContextFactory<TDbContext>(OptionsAction(optionsAction), contextLifetime)
            .AddScoped<GachnangScopedDbContextFactory<TDbContext, TDatabaseFilters, TDatabaseTriggers>>()
            .AddScoped<TDbContext>(sp =>
                sp
                    .GetRequiredService<
                        GachnangScopedDbContextFactory<TDbContext, TDatabaseFilters, TDatabaseTriggers>>()
                    .CreateDbContext())
            .AddDbContextMigrator<TDbContext>()
            .AddDbContextHealthCheck<TDbContext>();
    }

    /// <summary>
    ///     Registers the <see cref="GachnangDbContext" /> of type <typeparamref name="TDbContext" /> with the specified
    ///     options.
    ///     <para>
    ///         Also calls <see cref="AddDbContextMigrator{TDbContext}(IServiceCollection)" /> and
    ///         <see cref="AddDbContextHealthCheck{TDbContext}(IServiceCollection)" />.
    ///     </para>
    /// </summary>
    /// <inheritdoc
    ///     cref="EntityFrameworkServiceCollectionExtensions.AddDbContext{TContext}(IServiceCollection, Action{DbContextOptionsBuilder}, ServiceLifetime, ServiceLifetime)" />
    public static IServiceCollection AddGachnangDbContext<TDbContext>(
        this IServiceCollection serviceCollection,
        Action<DbContextOptionsBuilder>? optionsAction = null,
        ServiceLifetime contextLifetime = ServiceLifetime.Scoped)
        where TDbContext : GachnangDbContext
    {
        return serviceCollection.AddGachnangDbContext<TDbContext, IDatabaseFilters, IDatabaseTriggers>(
            optionsAction,
            contextLifetime);
    }

    /// <summary>
    ///     Registers the <see cref="GachnangDbContext" /> of type <typeparamref name="TDbContext" /> with the specified
    ///     options and enables DbContext pooling for this registration.
    ///     <para>
    ///         Also calls <see cref="AddDbContextMigrator{TDbContext}(IServiceCollection)" /> and
    ///         <see cref="AddDbContextHealthCheck{TDbContext}(IServiceCollection)" />.
    ///     </para>
    /// </summary>
    /// <inheritdoc
    ///     cref="EntityFrameworkServiceCollectionExtensions.AddDbContextPool{TContext}(IServiceCollection, Action{DbContextOptionsBuilder}, int)" />
    public static IServiceCollection AddGachnangDbContextPool<TDbContext, TDatabaseFilters, TDatabaseTriggers>(
        this IServiceCollection serviceCollection,
        Action<DbContextOptionsBuilder>? optionsAction = null,
        int poolSize = byte.MaxValue)
        where TDbContext : GachnangDbContext<TDatabaseFilters, TDatabaseTriggers>
        where TDatabaseFilters : class, IDatabaseFilters
        where TDatabaseTriggers : class, IDatabaseTriggers
    {
        return serviceCollection
            .AddPooledDbContextFactory<TDbContext>(OptionsAction(optionsAction), poolSize)
            .AddScoped<GachnangScopedDbContextFactory<TDbContext, TDatabaseFilters, TDatabaseTriggers>>()
            .AddScoped<TDbContext>(sp =>
                sp
                    .GetRequiredService<
                        GachnangScopedDbContextFactory<TDbContext, TDatabaseFilters, TDatabaseTriggers>>()
                    .CreateDbContext())
            .AddDbContextMigrator<TDbContext>()
            .AddDbContextHealthCheck<TDbContext>();
    }

    /// <summary>
    ///     Registers the <see cref="GachnangDbContext" /> of type <typeparamref name="TDbContext" /> with the specified
    ///     options and enables DbContext pooling for this registration.
    ///     <para>
    ///         Also calls <see cref="AddDbContextMigrator{TDbContext}(IServiceCollection)" /> and
    ///         <see cref="AddDbContextHealthCheck{TDbContext}(IServiceCollection)" />.
    ///     </para>
    /// </summary>
    /// <inheritdoc
    ///     cref="EntityFrameworkServiceCollectionExtensions.AddDbContextPool{TContext}(IServiceCollection, Action{DbContextOptionsBuilder}, int)" />
    public static IServiceCollection AddGachnangDbContextPool<TDbContext>(
        this IServiceCollection serviceCollection,
        Action<DbContextOptionsBuilder>? optionsAction = null,
        int poolSize = byte.MaxValue)
        where TDbContext : GachnangDbContext
    {
        return serviceCollection.AddGachnangDbContextPool<TDbContext, IDatabaseFilters, IDatabaseTriggers>(
            optionsAction,
            poolSize);
    }

    /// <summary>Adds a <see cref="DbContextMigrator{TDbContext}" /> for the specified <typeparamref name="TDbContext" />.</summary>
    /// <typeparam name="TDbContext">The type of the <see cref="DbContext" /> to migrate.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to register services onto.</param>
    public static IServiceCollection AddDbContextMigrator<TDbContext>(this IServiceCollection serviceCollection)
        where TDbContext : DbContext
    {
        return serviceCollection
            .AddSingleton<DbContextMigrator<TDbContext>>()
            .AddForward<IHostedService, DbContextMigrator<TDbContext>>();
    }

    /// <summary>Adds a <see cref="DbContextHealthCheck{TDbContext}" /> for the specified <typeparamref name="TDbContext" />.</summary>
    /// <typeparam name="TDbContext">The type of the <see cref="DbContext" /> to check its health.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to register services onto.</param>
    public static IServiceCollection AddDbContextHealthCheck<TDbContext>(this IServiceCollection serviceCollection)
        where TDbContext : DbContext
    {
        serviceCollection.AddHealthChecks().AddCheck<DbContextHealthCheck<TDbContext>>(typeof(TDbContext).Name);

        return serviceCollection
            .AddSingleton<DbContextHealthCheck<TDbContext>>()
            .AddForward<IHealthCheck, DbContextHealthCheck<TDbContext>>();
    }
}
