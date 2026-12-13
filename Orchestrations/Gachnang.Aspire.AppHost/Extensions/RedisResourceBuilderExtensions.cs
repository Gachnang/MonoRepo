using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Gachnang.Aspire.Extensions;

internal static class RedisResourceBuilderExtensions
{
    // clearCache: https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/custom-resource-commands
    public static IResourceBuilder<RedisResource> WithClearCacheCommand(this IResourceBuilder<RedisResource> builder)
    {
        CommandOptions commandOptions = new()
        {
            UpdateState = OnUpdateResourceState, IconName = "AnimalRabbitOff", IconVariant = IconVariant.Filled,
        };

        builder.WithCommand(
            "clear-cache",
            "Clear Cache",
            context => OnRunClearCacheCommandAsync(builder, context),
            commandOptions);

        return builder;
    }

    [SuppressMessage(
        "MA0004",
        "MA0004",
        Justification
            = "Every await in this method already uses ConfigureAwait(false); MA0004 (Meziantou.Analyzer 3.0.325) still reports the await-using construct for ConnectionMultiplexer in both its declaration and statement form (verified). The DisposeAsync await that await-using generates is compiler-generated; no user-written ConfigureAwait can cover it. The Aspire AppHost has no SynchronizationContext.")]
    private static async Task<ExecuteCommandResult> OnRunClearCacheCommandAsync(
        IResourceBuilder<RedisResource> builder,
        ExecuteCommandContext context)
    {
        string connectionString
            = await builder.Resource.GetConnectionStringAsync(context.CancellationToken).ConfigureAwait(false) ??
            throw new InvalidOperationException($"Unable to get the '{context.ResourceName}' connection string.");

        await using ConnectionMultiplexer connection
            = await ConnectionMultiplexer.ConnectAsync(connectionString).ConfigureAwait(false);
        IDatabase database = connection.GetDatabase();
        await database.ExecuteAsync("FLUSHALL").ConfigureAwait(false);

        return CommandResults.Success();
    }

    private static ResourceCommandState OnUpdateResourceState(UpdateCommandStateContext context)
    {
        return context.ResourceSnapshot.HealthStatus is HealthStatus.Healthy
            ? ResourceCommandState.Enabled
            : ResourceCommandState.Disabled;
    }
}
