using System.Collections.Concurrent;
using Gachnang.Core.Caching;

namespace Gachnang.Core.Persistence;

/// <summary>An in-memory <see cref="ICache" /> used as the inner cache for tests.</summary>
public sealed class CacheMock : ICache
{
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    /// <summary>Gets the number of keys currently stored.</summary>
    public int Count => _entries.Count;

    /// <summary>When set, every write that touches this key throws instead of storing anything.</summary>
    public string? FailKey { get; set; }

    /// <summary>
    ///     When set, every write waits this long before applying, so it finishes on a continuation like real cache
    ///     traffic.
    /// </summary>
    public TimeSpan? WriteDelay { get; set; }

    /// <inheritdoc />
    public ValueTask<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(_entries.ContainsKey(key));
    }

    /// <inheritdoc />
    public ValueTask<CacheTryGetResult<T>> TryGetValueAsync<T>(
        string key,
        CancellationToken cancellationToken = default)
    {
        bool exists = _entries.TryGetValue(key, out Entry entry);
        return ValueTask.FromResult(new CacheTryGetResult<T>(exists, entry.Value is T value ? value : default(T?)));
    }

    /// <inheritdoc />
    public async ValueTask<T> GetOrCreateAsync<TState, T>(
        string key,
        TState state,
        Func<TState, CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        CacheTryGetResult<T> result = await TryGetValueAsync<T>(key, cancellationToken);
        if (result is { Exists: true, Value: not null })
        {
            return result.Value;
        }

        T created = await factory(state, cancellationToken);
        await SetAsync(key, created, options, tags, cancellationToken);
        return created;
    }

    /// <inheritdoc />
    public ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return GetOrCreateAsync<object?, T>(key, null!, (_, ct) => factory(ct), options, tags, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        await DelayWriteAsync(cancellationToken);

        if (string.Equals(FailKey, key, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The key '{key}' cannot be stored.");
        }

        _entries[key] = new(value, tags is null ? [] : ToArray(tags));
    }

    /// <inheritdoc />
    public async ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        await DelayWriteAsync(cancellationToken);

        if (string.Equals(FailKey, key, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The key '{key}' cannot be removed.");
        }

        _entries.TryRemove(key, out _);
    }

    /// <inheritdoc />
    public async ValueTask RemoveAsync(IEnumerable<string>? keys, CancellationToken cancellationToken = default)
    {
        foreach (string key in ToArray(keys))
        {
            await RemoveAsync(key, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async ValueTask RemoveByTagAsync(IEnumerable<string>? tags, CancellationToken cancellationToken = default)
    {
        await DelayWriteAsync(cancellationToken);

        string[] tagArray = ToArray(tags);
        foreach (KeyValuePair<string, Entry> match in _entries
                     .Where(x => x.Value.Tags.Any(t => tagArray.Contains(t, StringComparer.Ordinal)))
                     .ToArray())
        {
            _entries.TryRemove(match.Key, out _);
        }
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        return RemoveByTagAsync([tag], cancellationToken);
    }

    private async Task DelayWriteAsync(CancellationToken cancellationToken)
    {
        if (WriteDelay is { } delay)
        {
            await Task.Delay(delay, cancellationToken);
        }
    }

    private static string[] ToArray(IEnumerable<string>? values)
    {
        return values switch
               {
                   null           => [],
                   string[] array => array,
                   _              => [.. values],
               };
    }

    private readonly record struct Entry(object? Value, string[] Tags);
}
