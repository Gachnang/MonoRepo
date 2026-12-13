using Gachnang.Core.Caching;

namespace Gachnang.Core.Persistence;

/// <summary>A cache that stores nothing, used wherever a test does not care about caching.</summary>
public sealed class NullCache : ICacheTransaction
{
    /// <inheritdoc />
    public bool IsOpen { get; private set; }

    /// <inheritdoc />
    public void Begin()
    {
        if (IsOpen)
        {
            throw new InvalidOperationException("The cache transaction has already begun and is already open.");
        }

        IsOpen = true;
    }

    /// <inheritdoc />
    public void Rollback()
    {
        IsOpen = false;
    }

    /// <inheritdoc />
    public ValueTask SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        IsOpen = false;
        return default(ValueTask);
    }

    /// <inheritdoc />
    public ValueTask<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(false);
    }

    /// <inheritdoc />
    public ValueTask<CacheTryGetResult<T>> TryGetValueAsync<T>(
        string key,
        CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(new CacheTryGetResult<T>(false, default(T?)));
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
        return factory(state, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return factory(cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return default(ValueTask);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        return default(ValueTask);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(IEnumerable<string>? keys, CancellationToken cancellationToken = default)
    {
        return default(ValueTask);
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(IEnumerable<string>? tags, CancellationToken cancellationToken = default)
    {
        return default(ValueTask);
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        return default(ValueTask);
    }
}
