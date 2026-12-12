using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Gachnang.Auth.AuthMigrations;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Filters;
using Gachnang.Core.Identity;

namespace Gachnang.Auth;

/// <summary>Runner class for executing migrations in the authentication module.</summary>
internal sealed class AuthMigratorRunner : IAuthMigratorRunner, IDisposable
{
    private readonly ActivitySource _activitySource;
    private readonly ILogger<AuthMigratorRunner> _logger;
    private readonly IOptions<AuthMigratorOptions> _options;
    private readonly IServiceProvider _serviceProvider;
    private readonly IAuthUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the <see cref="AuthMigratorRunner" /> class.</summary>
    /// <param name="serviceProvider">The service provider used to resolve dependencies required during migration.</param>
    /// <param name="unitOfWork">The unit of work instance that provides access to authentication-related data operations.</param>
    /// <param name="options">The configuration options for the migration runner.</param>
    /// <param name="logger">The logger instance used to log migration-related events and errors.</param>
    public AuthMigratorRunner(
        IServiceProvider serviceProvider,
        IAuthUnitOfWork unitOfWork,
        IOptions<AuthMigratorOptions> options,
        ILogger<AuthMigratorRunner> logger)
    {
        _serviceProvider = serviceProvider;
        _unitOfWork = unitOfWork;
        _options = options;
        _logger = logger;
        _activitySource = new(nameof(Gachnang));
    }

    /// <inheritdoc />
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification =
            "Standard migration orchestrator; each section is a necessary phase (get applied, list types, execute pending). Well-structured for its purpose.")]
    public async Task<bool> MigrateAsync(CancellationToken cancellationToken = default)
    {
        using Activity? activity = _activitySource.StartActivity("AuthMigratorRunner", ActivityKind.Internal, null);

        // create service scope
        _logger.LogInformation("Starting migration process");

        bool failed = false;
        try
        {
            // DbContextMigrator runs before this hosted service but swallows a failed schema migration: the
            // data migrations below can then all succeed against the outdated schema and report success, so
            // verify the schema first and fail the run when it is not current.
            await using (AsyncServiceScope schemaScope = _serviceProvider.CreateAsyncScope())
            {
                AuthDbContext authDbContext = schemaScope.ServiceProvider.GetRequiredService<AuthDbContext>();
                List<string> pendingSchemaMigrations =
                    (await authDbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
                if (pendingSchemaMigrations.Count > 0)
                {
                    _logger.LogError(
                        "The database schema is not up to date, {PendingMigrationCount} EF migrations are pending: {PendingMigrations}",
                        pendingSchemaMigrations.Count,
                        string.Join(", ", pendingSchemaMigrations));
                    return false;
                }

                // GetPendingMigrationsAsync only compares migration files to the history table; an entity change
                // with no migration added yields an empty list while DbContextMigrator bails on PendingModelChanges,
                // so also check HasPendingModelChanges to catch a model that is ahead of the applied schema.
                if (authDbContext.Database.HasPendingModelChanges())
                {
                    _logger.LogError(
                        "The database schema is not up to date, the DbContext model has changes that have no migration applied");
                    return false;
                }
            }

            // get all migrations already applied
            Task<IReadOnlyList<AuthMigration>> appliedMigrationsTask =
                _unitOfWork.AuthMigrations.GetAllAsync(null, true, cancellationToken);

            // get all migrations in assembly and db
            List<(Type Type, AuthMigrationAttribute? MigrationNameAttribute)> migrations = typeof(IAuthMigration)
                .Assembly.GetTypes()
                .Where(static type => typeof(IAuthMigration).IsAssignableFrom(type) && !type.IsAbstract)
                .Select(static type => (Type: type,
                    MigrationNameAttribute: type.GetCustomAttribute<AuthMigrationAttribute>()))
                .OrderBy(static x => x.MigrationNameAttribute?.MigrationName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            Dictionary<string, AuthMigration> appliedMigrations = (await appliedMigrationsTask)
                .GroupBy(m => m.MigrationName, StringComparer.Ordinal)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(m => m.CreationTime).First(),
                    StringComparer.Ordinal);

            foreach ((Type type, AuthMigrationAttribute? migrationNameAttribute) in migrations)
            {
                if (migrationNameAttribute == null)
                {
                    _logger.LogWarning(
                        "Migration name attribute is null for type {AuthMigrationName} and got skipped",
                        type.Name);
                    failed = true;
                    continue;
                }

                if (appliedMigrations.TryGetValue(
                        migrationNameAttribute.MigrationName,
                        out AuthMigration? appliedMigration))
                {
                    if (migrationNameAttribute.AlwaysRun)
                    {
                        _logger.LogDebug(
                            "Migration '{AuthMigrationName}' already applied at {AuthMigrationCreationTime:dd-MM-yy} but is configured to always run",
                            migrationNameAttribute.MigrationName,
                            appliedMigration.CreationTime);
                    }
                    else
                    {
                        _logger.LogDebug(
                            "Migration '{AuthMigrationName}' already applied at {AuthMigrationCreationTime:dd-MM-yy} and will be skipped",
                            migrationNameAttribute.MigrationName,
                            appliedMigration.CreationTime);

                        continue;
                    }
                }

                using (_activitySource.StartActivity(
                           migrationNameAttribute.MigrationName,
                           ActivityKind.Internal,
                           activity?.Id))
                {
                    if (!await MigrateAsync(type, migrationNameAttribute, appliedMigration, cancellationToken))
                    {
                        failed = true;
                        break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Migration process failed with an exception.");
            failed = true;
        }

        return !failed;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _activitySource.Dispose();
    }

    internal static async Task<ClaimsPrincipal> GetServiceAccountClaimsPrincipalAsync(IServiceProvider serviceProvider)
    {
        return await GetServiceAccountClaimsPrincipalAsync(
            serviceProvider.GetRequiredService<IAuthUserManager>(),
            serviceProvider.GetRequiredService<SignInManager<AuthUser>>(),
            serviceProvider.GetRequiredService<IDatabaseFilters>(),
            serviceProvider.GetRequiredService<IOptions<AuthMigratorOptions>>().Value);
    }

    private static async Task<ClaimsPrincipal> GetServiceAccountClaimsPrincipalAsync(
        IAuthUserManager authUserManager,
        SignInManager<AuthUser> signInManager,
        IDatabaseFilters databaseFilters,
        AuthMigratorOptions options)
    {
        AuthUser? serviceAccount;
        using (databaseFilters.OwnedByTenant.Disable())
        {
            serviceAccount = await authUserManager.FindByNameAsync(options.ServiceAccountAuthMigratorName);
        }

        if (serviceAccount == null)
        {
            throw new InvalidOperationException(
                $"Service account '{options.ServiceAccountAuthMigratorName}' not found, please ensure you have configured the service account correctly.");
        }

        bool isPasswordSet = await authUserManager.HasPasswordAsync(serviceAccount);
        AuthMigratorOptions.AuthMigratorOptionServiceAccount? migrationServiceAccountOption =
            options.ServiceAccounts.FirstOrDefault(x => x.ServiceAccountName.Equals(
                options.ServiceAccountAuthMigratorName,
                StringComparison.OrdinalIgnoreCase));

        if (isPasswordSet && string.IsNullOrEmpty(migrationServiceAccountOption?.ServiceAccountPassword))
        {
            throw new InvalidOperationException(
                $"Service account '{options.ServiceAccountAuthMigratorName}' has a password but it isn't configured, please ensure you have configured the service account correctly.");
        }

        if (isPasswordSet &&
            !await authUserManager.CheckPasswordAsync(
                serviceAccount,
                migrationServiceAccountOption!.ServiceAccountPassword!))
        {
            throw new InvalidOperationException(
                $"Service account '{options.ServiceAccountAuthMigratorName}' has a wrong password configured and could not log in.");
        }

        // sign in with service account
        return await signInManager.CreateUserPrincipalAsync(serviceAccount);
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification =
            "Only 4 lines over; try/catch/finally for error handling must stay together with the execution logic.")]
    private async Task<bool> MigrateAsync(
        Type type,
        AuthMigrationAttribute authMigrationNameAttribute,
        AuthMigration? appliedMigration,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Applying migration '{AuthMigrationName}'", authMigrationNameAttribute.MigrationName);

        // create migration instance and execute it
        await using (AsyncServiceScope migrationScope = _serviceProvider.CreateAsyncScope())
        {
            IDisposable? serviceAccountLogin = null;

            // login with service account if not already logged in and not creation/update of serviceAccount
            if (serviceAccountLogin == null &&
                !authMigrationNameAttribute.MigrationName.Equals(
                    AuthServiceAccount.MigrationName,
                    StringComparison.Ordinal))
            {
                ClaimsPrincipal claimsPrincipal =
                    await GetServiceAccountClaimsPrincipalAsync(migrationScope.ServiceProvider);
                serviceAccountLogin = migrationScope
                    .ServiceProvider.GetRequiredService<IAuthenticationState>()
                    .Change(new(claimsPrincipal));
            }

            try
            {
                IAuthUnitOfWork migrationUnitOfWork =
                    migrationScope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();

                await using (await migrationUnitOfWork.BeginAsync(cancellationToken))
                {
                    // run migration
                    IAuthMigration authMigration =
                        (IAuthMigration)ActivatorUtilities.CreateInstance(migrationScope.ServiceProvider, type);

                    await authMigration.MigrateAsync(cancellationToken);

                    // save that migration is applied
                    if (appliedMigration == null)
                    {
                        await migrationUnitOfWork.AuthMigrations.AddAsync(
                            new() { MigrationName = authMigrationNameAttribute.MigrationName },
                            cancellationToken);
                    }

                    await migrationUnitOfWork.CommitAsync(cancellationToken);
                }

                _logger.LogInformation(
                    "Applied migration '{AuthMigrationName}' successfully",
                    authMigrationNameAttribute.MigrationName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Migration '{AuthMigrationName}' failed",
                    authMigrationNameAttribute.MigrationName);
                return false;
            }
            finally
            {
                serviceAccountLogin?.Dispose();
            }
        }
    }
}