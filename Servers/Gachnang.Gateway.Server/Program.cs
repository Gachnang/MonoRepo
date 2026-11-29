// ReSharper disable ClassNeverInstantiated.Global

using Microsoft.Extensions.Options;
using NSwag.AspNetCore;
using Gachnang.Aspire;
using Gachnang.Core;
using Gachnang.Gateway.Extensions;
using Gachnang.Gateway.OpenApi;
using static Gachnang.Gateway.OpenApi.OpenApiService;

namespace Gachnang.Gateway;

/// <summary>Defines the entry point for the Gachnang Gateway application.</summary>
internal static class Program
{
    /// <summary>Entry point for the application.</summary>
    /// <param name="args">Contains command-line arguments passed to the application.</param>
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        ConfigureServices(builder);
        ConfigureYarp(builder);
        ConfigureOpenTelemetry(builder);
        ConfigureOpenApi(builder);
        WebApplication app = builder.Build();
        ConfigureApp(app);
        app.Run();
    }

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults(configureResilience: false);
        builder.Services.AddMemoryCache().AddSingleton<OpenApiService>();
    }

    private static void ConfigureYarp(WebApplicationBuilder builder)
    {
        IConfigurationSection reverseProxyConfiguration = builder.Configuration.GetSection(nameof(Yarp.ReverseProxy));
        builder
            .Services.Configure<ReverseProxyDocumentConfig>(reverseProxyConfiguration)
            .AddHttpForwarderWithServiceDiscovery()
            .AddReverseProxy()
            .AddServiceDiscoveryDestinationResolver()
            .AddOpenApi(reverseProxyConfiguration)
            .AddOpenApiRoutes();
    }

    private static void ConfigureOpenTelemetry(WebApplicationBuilder builder)
    {
        builder
            .Services.AddOpenTelemetry()
            .WithTracing(t =>
            {
                t.AddSource("Yarp.ReverseProxy");
            });
    }

    private static void ConfigureOpenApi(WebApplicationBuilder builder)
    {
        IConfigurationSection openApiConfiguration = builder.Configuration.GetSection(nameof(OpenApiOption));
        builder.Services.Configure<OpenApiOption>(openApiConfiguration);
    }

    private static void ConfigureApp(WebApplication app)
    {
        app.MapDefaultEndpoints();

        app.UseSwaggerUi(options =>
        {
            options.DocumentPath = "/openapi/{documentName}.json";
            options.Path = "/swagger";
            options.EnableTryItOut = true;
            options.WithCredentials = true;
            IOptions<OpenApiOption> openApiOptions = app.Services.GetRequiredService<IOptions<OpenApiOption>>();
            if (string.IsNullOrEmpty(openApiOptions.Value.OAuth.ClientId))
            {
                throw new InvalidOperationException("Swagger OAuth Client ID is not configured.");
            }

            if (string.IsNullOrEmpty(openApiOptions.Value.OAuth.ClientSecret))
            {
                throw new InvalidOperationException("Swagger OAuth Client secret is not configured.");
            }

            options.OAuth2Client = new()
            {
                ClientId = openApiOptions.Value.OAuth.ClientId,
                ClientSecret = openApiOptions.Value.OAuth.ClientSecret,
                AppName = openApiOptions.Value.OAuth.AppName,
                UsePkceWithAuthorizationCodeGrant = openApiOptions.Value.OAuth.UsePkceWithAuthorizationCodeGrant,
            };

            options.SwaggerRoutesFactory = async (request, token) =>
            {
                OpenApiService openApiService =
                    request.HttpContext.RequestServices.GetRequiredService<OpenApiService>();
                IReadOnlyDictionary<string, IReadOnlyDictionary<string, OpenApiDestination>> c =
                    await openApiService.GetOpenApiDocumentsAsync(token);

                return c
                    .SelectMany(d => d.Value.Values)
                    .SelectMany(d => d.OpenApiDtos)
                    .DistinctBy(d => d.DocumentName, StringComparer.OrdinalIgnoreCase)
                    .Select(d => new SwaggerUiRoute(d.DocumentName, $"openapi/{d.DocumentName}.json"));
            };
        });
        app.MapOpenApi().MapReverseProxy();
    }
}