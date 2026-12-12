using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;
using Microsoft.EntityFrameworkCore;

namespace Gachnang.Core.Contexts;

internal sealed class
    GachnangScopedDbContextFactory<TDbContext, TDatabaseFilters, TDatabaseTriggers> : IDbContextFactory<TDbContext>
    where TDbContext : GachnangDbContext<TDatabaseFilters, TDatabaseTriggers>
    where TDatabaseFilters : class, IDatabaseFilters
    where TDatabaseTriggers : class, IDatabaseTriggers
{
    private readonly IDbContextFactory<TDbContext> _originalFactory;
    private readonly IServiceProvider _serviceProvider;

    public GachnangScopedDbContextFactory(
        IDbContextFactory<TDbContext> originalFactory,
        IServiceProvider serviceProvider)
    {
        _originalFactory = originalFactory;
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc />
    public TDbContext CreateDbContext()
    {
        // we use the original factory (maybe PooledFactory)
        TDbContext context = _originalFactory.CreateDbContext();
        // and add the service provider to the created context
        context.ServiceProvider = _serviceProvider;
        return context;
    }
}
