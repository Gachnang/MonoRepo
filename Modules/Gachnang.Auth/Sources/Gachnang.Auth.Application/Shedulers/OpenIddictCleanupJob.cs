using System.Diagnostics;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace Gachnang.Auth.Shedulers;

/// <summary>Defines a Hangfire job to clean up OpenIddict data.
///     <para>Like OpenIddictQuartzJob. https://documentation.openiddict.com/integrations/quartz.html</para>
/// </summary>
internal sealed class OpenIddictCleanupJob : IDisposable
{
    private readonly ActivitySource _activitySource;
    private readonly IServiceProvider _serviceProvider;

    public OpenIddictCleanupJob(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _activitySource = new(nameof(Gachnang));
    }

    public void Dispose()
    {
        _activitySource.Dispose();
    }

    [Queue("auth")]
#pragma warning disable MA0051 // Method is too long
    public async Task ExecuteAsync(CancellationToken cancellationToken)
#pragma warning restore MA0051
    {
        // Exception handling: Collect exceptions to throw at the end
        List<Exception> exceptions = new();

        void HandleException(Exception ex)
        {
            switch (ex)
            {
                case TaskCanceledException:
                case OperationCanceledException:
                    return;
                case AggregateException aggregateException:
                    exceptions.AddRange(aggregateException.InnerExceptions);
                    break;
                default:
                    exceptions.Add(ex);
                    break;
            }
        }

        // activity, scope and filters
        using Activity? activity = _activitySource.StartActivity(nameof(OpenIddictCleanupJob));
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        ILogger<OpenIddictCleanupJob>
            logger = scope.ServiceProvider.GetRequiredService<ILogger<OpenIddictCleanupJob>>();
        logger.LogInformation("Starting OpenIddict cleanup job...");

        IAuthUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        using IDisposable softDelete = unitOfWork.DatabaseFilters.SoftDelete.Disable();
        using IDisposable ownedByUser = unitOfWork.DatabaseFilters.OwnedByUser.Disable();
        using IDisposable ownedByTenant = unitOfWork.DatabaseFilters.OwnedByTenant.Disable();

        TimeProvider timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        OpenIddictCleanupJobOptions options
            = scope.ServiceProvider.GetRequiredService<IOptions<OpenIddictCleanupJobOptions>>().Value;

        // TokenPruning
        if (!options.DisableTokenPruning)
        {
            activity?.AddEvent(new("Begin TokenPruning"));

            try
            {
                IOpenIddictTokenManager tokenManager
                    = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                DateTimeOffset threshold = timeProvider.GetUtcNow() - options.MinimumTokenLifespan;

                long prunedTokenCount = await tokenManager.PruneAsync(threshold, cancellationToken);

                logger.LogDebug("Pruned {PrunedTokenCount} tokens", prunedTokenCount);
                activity?.AddEvent(
                    new("Finished TokenPruning", tags: new() { { "PrunedTokenCount", prunedTokenCount } }));
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }
        }

        // AuthorizationPruning
        if (!options.DisableAuthorizationPruning)
        {
            activity?.AddEvent(new("Begin AuthorizationPruning"));

            try
            {
                IOpenIddictAuthorizationManager authorizationManager
                    = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();
                DateTimeOffset threshold = timeProvider.GetUtcNow() - options.MinimumAuthorizationLifespan;

                long prunedAuthorizationCount = await authorizationManager.PruneAsync(threshold, cancellationToken);

                logger.LogDebug("Pruned {PrunedAuthorizationCount} authorizations", prunedAuthorizationCount);
                activity?.AddEvent(
                    new(
                        "Finished TokenPruning",
                        tags: new() { { "PrunedAuthorizationCount", prunedAuthorizationCount } }));
            }
            catch (Exception ex)
            {
                HandleException(ex);
            }
        }

        if (exceptions.Count > 0)
        {
            logger.LogWarning("OpenIddict cleanup job completed with exceptions.");
            throw new AggregateException(
                "One or more errors occurred during the OpenIddict cleanup job execution.",
                exceptions);
        }

        logger.LogInformation("OpenIddict cleanup job completed successfully.");
    }
}
