using Gachnang.Core.Extensions;
using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Core.Shedulers.</summary>
public static class ServiceRegistrationCoreShedulers
{
    /// <summary>Adds the Gachnang.Hangfire.Application services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="optionsAction">An optional action to configure the <see cref="BackgroundJobServerOptions" />.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangCoreShedulers(
        this IServiceCollection serviceCollection,
        Action<IServiceProvider, BackgroundJobServerOptions>? optionsAction = null)
    {
        IConfiguration configuration = serviceCollection.GetConfiguration();

        serviceCollection
            // dependencies
            .AddGachnangCoreApplication()
            // hangfire
            .AddHangfire(config =>
            {
                config
                    .UseSimpleAssemblyNameTypeSerializer()
                    .UseRecommendedSerializerSettings()
                    .UseSqlServerStorage(
                        configuration.GetConnectionString("Hangfire") ??
                        throw new InvalidOperationException(
                            "No connection string named 'Hangfire' found in the configuration."));
            });

        // This services could be registered multiple times
        // do not run multiple servers in parallel: For that we have to collect all options actions and invoke them in the server registration.
        if (serviceCollection.TryGet<List<Action<IServiceProvider, BackgroundJobServerOptions>?>>(
                out ServiceDescriptor? serviceDescriptor) &&
            serviceDescriptor.ImplementationInstance is List<Action<IServiceProvider, BackgroundJobServerOptions>?>
                actions)
        {
            actions.Add(optionsAction);
        }
        else
        {
            serviceCollection.AddSingleton(
                new List<Action<IServiceProvider, BackgroundJobServerOptions>?>([optionsAction]));

            serviceCollection.AddHangfireServer((provider, options) =>
            {
                provider
                    .GetRequiredService<List<Action<IServiceProvider, BackgroundJobServerOptions>?>>()
                    .ForEach(action => action?.Invoke(provider, options));
            });
        }

        return serviceCollection;
    }

    /// <summary>Configures the application to use Gachnang.Core.Shedulers.</summary>
    /// <param name="app">
    ///     The application builder is used to configure middleware components in the request processing
    ///     pipeline.
    /// </param>
    public static IApplicationBuilder UseGachnangCoreShedulers(this IApplicationBuilder app)
    {
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapHangfireDashboard();
        });
        return app.UseHangfireDashboard();
    }
}
