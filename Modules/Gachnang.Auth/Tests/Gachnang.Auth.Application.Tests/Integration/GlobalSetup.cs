using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.Contexts;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Persistence.Extensions;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Integration;

/// <summary>Global setup for the Gachnang.Auth.Application integration tests.</summary>
public static class GlobalSetup
{
    /// <summary>Builds a service provider configured for integration testing of the Auth application layer.</summary>
    /// <param name="connectionString">The connection string to the database under test.</param>
    /// <param name="serviceCollectionConfigure">Optional DI customization.</param>
    /// <param name="ensureDbCreated">If true, ensures database is created.</param>
    /// <param name="configurationConfigure">Optional configuration customization.</param>
    internal static async Task<ServiceProvider> GetServiceProviderAsync(
        string connectionString,
        Action<IServiceCollection>? serviceCollectionConfigure = null,
        bool ensureDbCreated = true,
        Action<Dictionary<string, string?>>? configurationConfigure = null)
    {
        ServiceProvider serviceProvider = AbstractGlobalSetup.CreateServiceProvider(
            connectionString,
            dictionary =>
            {
                dictionary["ConnectionStrings:AuthDbContext"] = connectionString;
                configurationConfigure?.Invoke(dictionary);
            },
            sc =>
            {
                sc.AddLogging();
                sc.AddGachnangAuthPersistence();
                sc.AddGachnangAuthApplication(false);
                sc.AddDbContextForTesting<AuthDbContext>();

                // Integration tests exercise service and persistence logic, not authorisation:
                // register a permissive IAuthorisation (last registration wins) so services with
                // ValidateRightAsync calls work without an authenticated test user.
                sc.AddScoped<IAuthorisation>(_ => new AllowAllAuthorisation());
                serviceCollectionConfigure?.Invoke(sc);
            });

        if (ensureDbCreated)
        {
            await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
            AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
            await context.Database.EnsureCreatedAsync();
        }

        return serviceProvider;
    }
}

/// <summary>Test double that allows every right check.</summary>
internal sealed class AllowAllAuthorisation : IAuthorisation
{
    /// <inheritdoc />
    public ValueTask<Result<bool, Problem>> HasRightAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        return new(true);
    }

    /// <inheritdoc />
    public ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return new(new HashSet<string>(StringComparer.Ordinal));
    }

    /// <inheritdoc />
    public ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
    {
        return new((Problem?)null);
    }
}