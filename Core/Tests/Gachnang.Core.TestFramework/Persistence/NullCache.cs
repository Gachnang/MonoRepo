using Gachnang.Core.Caching;

namespace Gachnang.Core.Persistence;

/// <summary>A cache that stores nothing, used wherever a test does not care about caching.</summary>
public sealed class NullCache : ICacheTransaction
{
    private bool _isOpen;

    /// <inheritdoc />
    public bool IsOpen => _isOpen;

    /// <inheritdoc />
    public void Begin()
    {
        if (_isOpen)
        {
            throw new InvalidOperationException("The cache transaction has already begun and is already open.");
        }

        _isOpen = true;
    }

    /// <inheritdoc />
    public void Rollback()
    {
        _isOpen = false;
    }

    /// <inheritdoc />
    public ValueTask SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        _isOpen = false;
        return default;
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
        return ValueTask.FromResult(new CacheTryGetResult<T>(false, default));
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
        return default;
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        return default;
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(IEnumerable<string>? keys, CancellationToken cancellationToken = default)
    {
        return default;
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(IEnumerable<string>? tags, CancellationToken cancellationToken = default)
    {
        return default;
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        return default;
    }
}