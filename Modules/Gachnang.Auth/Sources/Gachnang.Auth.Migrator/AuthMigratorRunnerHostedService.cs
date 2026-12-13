using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Gachnang.Auth;

internal sealed class AuthMigratorRunnerHostedService : IHostedService
{
    private readonly IAuthMigratorRunner _authMigratorRunner;
    private readonly IHostApplicationLifetime _hostApplicationLifetime;
    private readonly ILogger<AuthMigratorRunnerHostedService> _logger;
    private readonly IOptions<AuthMigratorOptions> _options;

    public AuthMigratorRunnerHostedService(
        IHostApplicationLifetime hostApplicationLifetime,
        IAuthMigratorRunner authMigratorRunner,
        IOptions<AuthMigratorOptions> options,
        ILogger<AuthMigratorRunnerHostedService> logger)
    {
        _hostApplicationLifetime = hostApplicationLifetime;
        _authMigratorRunner = authMigratorRunner;
        _options = options;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting migration");
        bool succeeded = await _authMigratorRunner.MigrateAsync(cancellationToken);
        if (!succeeded)
        {
            // a hosted service has no other channel to the process exit code; the CLR uses it when Main returns
            _logger.LogError("Migration failed, the application will exit with code 1");
            Environment.ExitCode = 1;
        }
        else
        {
            _logger.LogInformation("Migration completed successfully");
        }

        if (_options.Value.CloseApplicationAfterCompletion)
        {
            _logger.LogInformation("Application will be shut down per configuration");
            _hostApplicationLifetime.StopApplication();
        }
        else
        {
            _logger.LogInformation("Application will not be shut down per configuration");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
