using Gachnang.Core.Caching;
using Microsoft.Extensions.Caching.Hybrid;

namespace Gachnang.Core.Extensions;

/// <summary>Provides extension methods for working with <see cref="HybridCache" /> instances.</summary>
internal static class HybridCacheExtensions
{
    /// <summary>
    ///     The options with disabled write operations. This is the magic behind <see cref="TryGetValueAsync{T}" /> and
    ///     <see cref="ExistsAsync" /> without writing. We rely on <see cref="HybridCache" /> behavior to avoid actual writes.
    /// </summary>
    private static readonly HybridCacheEntryOptions Options = new()
    {
        Flags = HybridCacheEntryFlags.DisableLocalCacheWrite | HybridCacheEntryFlags.DisableDistributedCacheWrite,
    };

    /// <summary>Returns true if the cache contains an item with a matching key.</summary>
    /// <param name="cache">An instance of <see cref="HybridCache" /></param>
    /// <param name="key">The name (key) of the item to search for in the cache.</param>
    /// <param name="cancellationToken">
    ///     The <see cref="CancellationToken" /> used to propagate notifications that the operation
    ///     should be canceled.
    /// </param>
    /// <returns>True if the item exists already. False if it doesn't.</returns>
    /// <remarks>Will never add or alter the state of any items in the cache.</remarks>
    public static async ValueTask<bool> ExistsAsync(
        this HybridCache cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        return await cache.TryGetValueAsync<object>(key, cancellationToken);
    }

    /// <summary>
    ///     Returns true if the cache contains an item with a matching key, along with the value of the matching cache
    ///     entry.
    /// </summary>
    /// <typeparam name="T">The type of the value of the item in the cache.</typeparam>
    /// <param name="cache">An instance of <see cref="HybridCache" /></param>
    /// <param name="key">The name (key) of the item to search for in the cache.</param>
    /// <param name="cancellationToken">
    ///     The <see cref="CancellationToken" /> used to propagate notifications that the operation
    ///     should be canceled.
    /// </param>
    /// <returns>A tuple of <see cref="bool" /> and the object (if found) retrieved from the cache.</returns>
    /// <remarks>Will never add or alter the state of any items in the cache.</remarks>
    public static async ValueTask<CacheTryGetResult<T>> TryGetValueAsync<T>(
        this HybridCache cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        bool exists = true;

        T result = await cache.GetOrCreateAsync<object, T>(
            key,
            null!,
            (_, _) =>
            {
                exists = false;
                return new(default(T)!);
            },
            Options,
            null,
            cancellationToken);

        return new(exists, result);
    }
}
