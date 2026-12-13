using Gachnang.Core.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Auth.Migrator.</summary>
public static class ServiceRegistrationAuthMigrator
{
    /// <summary>Adds the Gachnang.Auth.Application services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthMigrator(this IServiceCollection serviceCollection)
    {
        IConfiguration configuration = serviceCollection.GetConfiguration();
        return serviceCollection
            .AddGachnangAuthApplication(false)
            .Configure<AuthMigratorOptions>(configuration.GetSection(nameof(AuthMigratorOptions)))
            .AddScoped<IAuthMigratorRunner, AuthMigratorRunner>()
            // the AuthMigratorRunnerHostedService will run the migration and stop the application when configured to do so;
            // the DbContextMigrator<AuthDbContext> hosted service registered by AddGachnangAuthApplication(false) above
            // must stay in front of it, so the data migrations run on a schema the runner itself has applied
            .AddHostedService<AuthMigratorRunnerHostedService>();
    }
}
