using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.UrlShortener.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.UrlShortener;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.UrlShortener.</summary>
public static class ServiceRegistrationUrlShortenerPersistence
{
    /// <summary>Adds the Gachnang.UrlShortener services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangUrlShortenerPersistence(this IServiceCollection serviceCollection)
    {
        IConfiguration configuration = serviceCollection.GetConfiguration();
        return serviceCollection
            // dependencies
            .AddGachnangCorePersistence()
            // context
            .AddGachnangDbContextPool<UrlShortenerDbContext>(options =>
            {
                options.UseSqlServer(
                    configuration.GetConnectionString("UrlShortenerDbContext") ??
                    throw new InvalidOperationException("Connection string 'UrlShortenerDbContext' not found."),
                    sqlServerOptionsAction =>
                    {
                        sqlServerOptionsAction.MigrationsHistoryTable(
                            "__MigrationsHistory",
                            UrlShortenerDbContext.Schema);
                        sqlServerOptionsAction.MigrationsAssembly(typeof(UrlShortenerDbContext).Assembly.FullName);
                    });
            })
            .AddScoped<IUrlShortenerUnitOfWork, UrlShortenerUnitOfWork>();
    }
}
