using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthScopes;
using Gachnang.Auth.AuthTokens;
using Gachnang.Auth.Contexts;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Auth.Persistence.</summary>
public static class ServiceRegistrationAuthPersistence
{
    /// <summary>Adds the Gachnang.Auth services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthPersistence(this IServiceCollection serviceCollection)
    {
        IConfiguration configuration = serviceCollection.GetConfiguration();
        return serviceCollection
            // dependencies
            .AddGachnangCorePersistence()
            .AddGachnangAuthDomain()
            // context
            .AddGachnangDbContextPool<AuthDbContext>(options => ContextOption(options, configuration))
            .AddScoped<IAuthUnitOfWork, AuthUnitOfWork>();
    }

    internal static void ContextOption(DbContextOptionsBuilder options, IConfiguration? configuration)
    {
        options.UseSqlServer(
            configuration?.GetConnectionString("AuthDbContext"),
            sqlServerOptionsAction =>
            {
                sqlServerOptionsAction.MigrationsHistoryTable("__MigrationsHistory", AuthDbContext.Schema);
                sqlServerOptionsAction.MigrationsAssembly(typeof(AuthDbContext).Assembly.FullName);

                sqlServerOptionsAction.EnableRetryOnFailure();
            });

        options.UseOpenIddict<AuthApplication, AuthAuthorization, AuthScope, AuthToken, Guid>();
    }
}
