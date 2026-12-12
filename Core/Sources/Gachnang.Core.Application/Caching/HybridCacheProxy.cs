using Gachnang.Core.Extensions;
using Microsoft.Extensions.Caching.Hybrid;

namespace Gachnang.Core.Caching;

internal sealed class HybridCacheProxy : ICache
{
    private readonly HybridCache _hybridCache;

    public HybridCacheProxy(HybridCache hybridCache)
    {
        _hybridCache = hybridCache;
    }

    /// <inheritdoc />
    public ValueTask<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        return _hybridCache.ExistsAsync(key, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<CacheTryGetResult<T>> TryGetValueAsync<T>(
        string key,
        CancellationToken cancellationToken = default)
    {
        return _hybridCache.TryGetValueAsync<T>(key, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<T> GetOrCreateAsync<TState, T>(
        string key,
        TState state,
        Func<TState, CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return _hybridCache.GetOrCreateAsync(
            key,
            state,
            factory,
            ToHybridCacheEntryOptions(options),
            tags,
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return _hybridCache.GetOrCreateAsync(key, factory, ToHybridCacheEntryOptions(options), tags, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return _hybridCache.SetAsync(key, value, ToHybridCacheEntryOptions(options), tags, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        return _hybridCache.RemoveAsync(key, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        return _hybridCache.RemoveAsync(keys, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        return _hybridCache.RemoveByTagAsync(tags, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        return _hybridCache.RemoveByTagAsync(tag, cancellationToken);
    }

    private static HybridCacheEntryOptions? ToHybridCacheEntryOptions(CacheEntryOptions? cacheEntryOptions)
    {
        return cacheEntryOptions == null
            ? null
            : new HybridCacheEntryOptions { Expiration = cacheEntryOptions.Expiration };
    }
}
