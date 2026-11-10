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
        await _authMigratorRunner.MigrateAsync(cancellationToken);
        if (_options.Value.CloseApplicationAfterCompletion)
        {
            _logger.LogInformation("Migration completed, application will be shut down per configuration");
            _hostApplicationLifetime.StopApplication();
        }
        else
        {
            _logger.LogInformation("Migration completed, application will not be shut down per configuration");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}