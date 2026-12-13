using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Auth.Shedulers;

/// <summary>Defines the options for the OpenIddict cleanup job <see cref="OpenIddictCleanupJob" />.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Bound by Microsoft.Extensions.Configuration (Configure<OpenIddictCleanupJobOptions> in ServiceRegistrationAuthApplication): the configuration binder writes the flags by reflection; OpenIddictCleanupJob reads them to skip the authorization and token pruning passes.")]
public sealed class OpenIddictCleanupJobOptions
{
    /// <summary>Gets or sets a boolean indicating whether authorizations pruning should be disabled.</summary>
    public bool DisableAuthorizationPruning { get; set; }

    /// <summary>Gets or sets a boolean indicating whether tokens pruning should be disabled.</summary>
    public bool DisableTokenPruning { get; set; }

    /// <summary>
    ///     Gets or sets the minimum lifespan authorizations must have to be pruned. By default, this value is set to 14
    ///     days and cannot be less than 10 minutes.
    /// </summary>
    public TimeSpan MinimumAuthorizationLifespan { get; set; } = TimeSpan.FromDays(14);

    /// <summary>
    ///     Gets or sets the minimum lifespan tokens must have to be pruned. By default, this value is set to 14 days and
    ///     cannot be less than 10 minutes.
    /// </summary>
    public TimeSpan MinimumTokenLifespan { get; set; } = TimeSpan.FromDays(14);

    /// <summary>Gets or sets the cron expression for the scheduler job. Default is set to run hourly "0 * * * *".</summary>
    public string CronExpression { get; set; } = "0 * * * *";
}
