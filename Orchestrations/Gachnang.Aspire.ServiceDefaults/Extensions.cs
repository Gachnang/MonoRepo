using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Gachnang.Aspire;

/// <summary>
///     Adds common .NET Aspire services: service discovery, resilience, health checks, and OpenTelemetry. This
///     project should be referenced by each service project in your solution. To learn more about using this project, see
///     <see href="https://aka.ms/dotnet/aspire/service-defaults" />.
/// </summary>
public static class Extensions
{
    /// <summary>
    ///     Configures default service configurations for an application builder, including OpenTelemetry, health checks,
    ///     and service discovery.
    /// </summary>
    /// <typeparam name="TBuilder">This type parameter is used to specify the type of the application builder being configured.</typeparam>
    /// <param name="builder">
    ///     This parameter represents the application builder instance that will be modified with default
    ///     service configurations.
    /// </param>
    /// <param name="configureResilience">
    ///     <see langword="true" /> to add the standard resilience handler to the default
    ///     <see cref="HttpClient" /> configuration. A host that gives every named client its own handler sets it to
    ///     <see langword="false" />, or the two stack.
    /// </param>
    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder, bool configureResilience = true)
        where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();
        builder.AddDefaultHealthChecks();

        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            // Turn on resilience by default
            if (configureResilience)
            {
                http.AddStandardResilienceHandler();
            }

            // Turn on service discovery by default
            http.AddServiceDiscovery();
        });

        // redis
        if (!string.IsNullOrEmpty(builder.Configuration.GetConnectionString("redis")))
        {
            builder.AddRedisDistributedCache("redis");
        }

        return builder;
    }

    private static void ConfigureOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder
            .Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(nameof(Gachnang))
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddProcessInstrumentation();
            })
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(builder.Environment.ApplicationName, nameof(Gachnang))
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation();
            });

        builder.AddOpenTelemetryExporters();
    }

    private static void AddOpenTelemetryExporters<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        bool useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        if (useOtlpExporter)
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }
    }

    private static void AddDefaultHealthChecks<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder
            .Services.AddHealthChecks()
            // Add a default liveness check to ensure app is responsive
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);
    }

    /// <summary>Configures default endpoints for a web application in development environments.</summary>
    /// <param name="app">The web application instance to which default endpoints are added.</param>
    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        // Adding health checks endpoints to applications in non-development environments has security implications.
        // See https://aka.ms/dotnet/aspire/healthchecks for details before enabling these endpoints in non-development environments.
        // We secure the endpoint over a proxy, otherwise "if (app.Environment.IsDevelopment())" should be added here

        // All health checks must pass for app to be considered ready to accept traffic after starting
        app.MapHealthChecks("/health", new() { ResponseWriter = HealthChecksResponseWriterAsync });

        // Only health checks tagged with the "live" tag must pass for app to be considered alive
        app.MapHealthChecks("/alive", new() { Predicate = r => r.Tags.Contains("live") });

        return app;
    }

    private static async Task HealthChecksResponseWriterAsync(HttpContext context, HealthReport healthReport)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        JsonWriterOptions options = new() { Indented = true };

        using MemoryStream memoryStream = new();
        await using (Utf8JsonWriter jsonWriter = new(memoryStream, options))
        {
            jsonWriter.WriteStartObject();
            jsonWriter.WriteString("status", healthReport.Status.ToString());
            jsonWriter.WriteStartObject("results");

            foreach (KeyValuePair<string, HealthReportEntry> healthReportEntry in healthReport.Entries)
            {
                jsonWriter.WriteStartObject(healthReportEntry.Key);
                jsonWriter.WriteString("status", healthReportEntry.Value.Status.ToString());
                jsonWriter.WriteString("description", healthReportEntry.Value.Description);
                jsonWriter.WriteStartObject("data");

                foreach (KeyValuePair<string, object> item in healthReportEntry.Value.Data)
                {
                    jsonWriter.WritePropertyName(item.Key);

                    JsonSerializer.Serialize(jsonWriter, item.Value, item.Value.GetType());
                }

                jsonWriter.WriteEndObject();
                jsonWriter.WriteEndObject();
            }

            jsonWriter.WriteEndObject();
            jsonWriter.WriteEndObject();
        }

        await context.Response.WriteAsync(Encoding.UTF8.GetString(memoryStream.ToArray()), context.RequestAborted);
    }
}
