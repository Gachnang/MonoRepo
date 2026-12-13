using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Gachnang.Core;

/// <summary>
///     Spins up an in-memory ASP.NET Core server for endpoint tests, exposing a live <see cref="HttpClient" /> and
///     the underlying <see cref="HttpMessageHandler" /> so generated clients can be wired to it.
/// </summary>
public sealed class TestServerHost : IDisposable
{
    private readonly WebApplication _app;

    /// <summary>Creates and starts a test server.</summary>
    /// <param name="configureServices">Configures dependency injection on the host builder.</param>
    /// <param name="configureApp">
    ///     Configures the request pipeline. Runs after routing and exception handling are installed, so
    ///     any middleware added here is covered by exception surfacing.
    /// </param>
    /// <param name="environmentName">
    ///     The environment the host runs as; Development default gives wildcard CORS, loopback proxy
    ///     trust and the Swagger UI fallback. Pass <see cref="Environments.Production" /> to exercise the fail-fast startup
    ///     checks of deployed environments.
    /// </param>
    [SuppressMessage(
        "ReSharper",
        "VSTHRD002",
        Justification
            = "Test-process host lifecycle; the test runner has no synchronization context, so blocking on the in-memory TestServer startup cannot deadlock, and an async startup would ripple through the constructor-based fixture API.")]
    public TestServerHost(
        Action<IServiceCollection> configureServices,
        Action<WebApplication>? configureApp = null,
        string? environmentName = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { EnvironmentName = environmentName ?? Environments.Development });
        builder.WebHost.UseTestServer();

        configureServices(builder.Services);

        _app = builder.Build();
        _app.UseRouting();
        UseExceptionSurfacingMiddleware(_app);
        configureApp?.Invoke(_app);

        // Start the server
        _app.StartAsync().GetAwaiter().GetResult();

        HttpClient = _app.GetTestClient();
        Handler = _app.GetTestServer().CreateHandler();
    }

    /// <summary>Gets an HTTP client bound to the test server.</summary>
    public HttpClient HttpClient { get; }

    /// <summary>Gets the handler for the test server, used when building generated clients.</summary>
    public HttpMessageHandler Handler { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        // WebApplication implements IDisposable explicitly, so a cast is required.
        ((IDisposable)_app).Dispose();
        HttpClient.Dispose();
        Handler.Dispose();
    }

    /// <summary>
    ///     Surfaces server-side exceptions in test responses: maps <see cref="KeyNotFoundException" /> to 404 and writes
    ///     the full exception into the body on any other failure, so it shows up when a test fails with a 5xx.
    /// </summary>
    private static void UseExceptionSurfacingMiddleware(WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (KeyNotFoundException ex)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsync(ex.Message);
            }
            catch (Exception ex)
            {
                await Console.Error.WriteLineAsync(
                    $"[testserver] {context.Request.Method} {context.Request.Path}{context.Request.QueryString}\n{ex}");
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsync(ex.ToString());
            }
        });
    }
}
