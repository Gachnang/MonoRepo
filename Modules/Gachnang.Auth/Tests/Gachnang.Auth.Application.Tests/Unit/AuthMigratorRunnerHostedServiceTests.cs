using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Gachnang.Auth.Unit;

/// <summary>Tests that the migrator hosted service reports a failed migration as a failing process.</summary>
public class AuthMigratorRunnerHostedServiceTests
{
    /// <summary>Tests that the process exit code becomes 1 when the migration reports failure.</summary>
    [Fact(DisplayName = "StartAsync_WhenMigrationFails_ShouldSetExitCodeToOne")]
    public async Task StartAsync_WhenMigrationFails_ShouldSetExitCodeToOne_Async()
    {
        // Arrange
        int originalExitCode = Environment.ExitCode;
        TestHostApplicationLifetime lifetime = new();
        AuthMigratorRunnerHostedService service = CreateService(false, true, lifetime);
        try
        {
            Environment.ExitCode = 0;

            // Act
            await service.StartAsync(CancellationToken.None);

            // Assert
            Assert.Equal(1, Environment.ExitCode);
            Assert.True(lifetime.Stopped);
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
        }
    }

    /// <summary>Tests that the process exit code stays 0 when the migration succeeds.</summary>
    [Fact(DisplayName = "StartAsync_WhenMigrationSucceeds_ShouldKeepExitCodeZero")]
    public async Task StartAsync_WhenMigrationSucceeds_ShouldKeepExitCodeZero_Async()
    {
        // Arrange
        int originalExitCode = Environment.ExitCode;
        TestHostApplicationLifetime lifetime = new();
        AuthMigratorRunnerHostedService service = CreateService(true, false, lifetime);
        try
        {
            Environment.ExitCode = 0;

            // Act
            await service.StartAsync(CancellationToken.None);

            // Assert
            Assert.Equal(0, Environment.ExitCode);
            Assert.False(lifetime.Stopped);
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
        }
    }

    private static AuthMigratorRunnerHostedService CreateService(
        bool migrationSucceeded,
        bool closeApplicationAfterCompletion,
        IHostApplicationLifetime lifetime)
    {
        return new AuthMigratorRunnerHostedService(
            lifetime,
            new TestAuthMigratorRunner(migrationSucceeded),
            Options.Create(new AuthMigratorOptions { CloseApplicationAfterCompletion = closeApplicationAfterCompletion }),
            NullLogger<AuthMigratorRunnerHostedService>.Instance);
    }

    /// <summary>An <see cref="IAuthMigratorRunner" /> returning a fixed migration result.</summary>
    private sealed class TestAuthMigratorRunner : IAuthMigratorRunner
    {
        private readonly bool succeeded;

        public TestAuthMigratorRunner(bool migrationSucceeded)
        {
            succeeded = migrationSucceeded;
        }

        public Task<bool> MigrateAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(succeeded);
        }
    }

    /// <summary>An <see cref="IHostApplicationLifetime" /> recording the call to <see cref="StopApplication" />.</summary>
    private sealed class TestHostApplicationLifetime : IHostApplicationLifetime
    {
        public bool Stopped { get; private set; }

        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication()
        {
            Stopped = true;
        }
    }
}
