namespace Gachnang.Core.Caching;

/// <summary>
///     An <see cref="ICacheTransaction" /> that buffers all write operations while the transaction is open and applies
///     them, in order, to the underlying <see cref="ICache" /> when <see cref="ICacheTransaction.SaveChangesAsync" /> is
///     called.
///     <para>
///         While the transaction is open, buffered writes are visible to reads of the same key (read-your-writes). A
///         buffered tag removal only shadows keys that were written through this instance; entries already stored in the
///         underlying cache stay readable until the flush.
///     </para>
///     <para>While the transaction is closed, all operations are forwarded to the underlying cache immediately.</para>
///     <para>This class is thread-safe.</para>
/// </summary>
internal sealed class TransactionalCache : ICacheTransaction, IDisposable
{
    private readonly List<PendingChange> _pending = [];
    private readonly ReaderWriterLockSlim _pendingLock = new();

    private volatile bool _isOpen;

    /// <summary>Initializes a new instance of the <see cref="TransactionalCache" /> class.</summary>
    /// <param name="inner">The cache all operations are forwarded to when they get applied.</param>
    public TransactionalCache(ICache inner)
    {
        Inner = inner;
    }

    private ICache Inner { get; }

    /// <inheritdoc />
    public bool IsOpen => _isOpen;

    /// <inheritdoc />
    public void Begin()
    {
        _pendingLock.EnterWriteLock();
        try
        {
            if (_isOpen)
            {
                throw new InvalidOperationException(
                    "The cache transaction has already begun and is already open. Save or discard the pending changes before beginning a new one.");
            }

            _isOpen = true;
        }
        finally
        {
            _pendingLock.ExitWriteLock();
        }
    }

    /// <inheritdoc />
    public void Rollback()
    {
        _pendingLock.EnterWriteLock();
        try
        {
            _pending.Clear();
            _isOpen = false;
        }
        finally
        {
            _pendingLock.ExitWriteLock();
        }
    }

    /// <inheritdoc />
    public async ValueTask SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        PendingChange[] changes;
        _pendingLock.EnterWriteLock();
        try
        {
            changes = [.. _pending];
            _pending.Clear();
            _isOpen = false;
        }
        finally
        {
            _pendingLock.ExitWriteLock();
        }

        // every change is applied on its own so one failing change does not drop the ones behind it. the pending lock is
        // never held over an await: it is thread affine, so a continuation could neither release it nor reach the buffer.
        List<(PendingChange Change, Exception Error)>? failures = null;
        foreach (PendingChange change in changes)
        {
            try
            {
                await change.Apply(cancellationToken);
            }
            catch (Exception ex)
            {
                (failures ??= []).Add((change, ex));
            }
        }

        if (failures is null)
        {
            return;
        }

        // the transaction is closed, so what could not be applied waits in the buffer for the next flush
        _pendingLock.EnterWriteLock();
        try
        {
            foreach ((PendingChange change, Exception _) in failures)
            {
                _pending.Add(change);
            }
        }
        finally
        {
            _pendingLock.ExitWriteLock();
        }

        throw new AggregateException(failures.Select(failure => failure.Error).ToArray());
    }

    /// <inheritdoc />
    public async ValueTask<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        return TryGetShadowedResult(key, out CacheTryGetResult<object?> shadowed)
            ? shadowed.Exists
            : await Inner.ExistsAsync(key, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<CacheTryGetResult<T>> TryGetValueAsync<T>(
        string key,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetShadowedResult(key, out CacheTryGetResult<object?> shadowed))
        {
            return await Inner.TryGetValueAsync<T>(key, cancellationToken);
        }

        if (!shadowed.Exists)
        {
            return new(false, default(T?));
        }

        // a buffered value of another type is a miss; a buffered null stays a hit for every nullable T
        return shadowed.Value switch
               {
                   T value                      => new(true, value),
                   null when default(T) is null => new(true, default(T?)),
                   _                            => new(false, default(T?)),
               };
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
        if (!_isOpen)
        {
            return await Inner.GetOrCreateAsync(key, state, factory, options, tags, cancellationToken);
        }

        CacheTryGetResult<T> result = await TryGetValueAsync<T>(key, cancellationToken);
        if (result.Exists)
        {
            return result.Value!;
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
        return !_isOpen
            ? Inner.GetOrCreateAsync(key, factory, options, tags, cancellationToken)
            : GetOrCreateAsync<object?, T>(key, null!, (_, ct) => factory(ct), options, tags, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<string> tagArray = tags is null ? Array.Empty<string>() : tags.ToArray();
        PendingChange change = new(
            key,
            value,
            tagArray,
            false,
            ct => Inner.SetAsync(key, value, options, tagArray, ct));

        return TryBuffer(change)
            ? ValueTask.CompletedTask
            : Inner.SetAsync(key, value, options, tagArray, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        PendingChange change = new(key, null, Array.Empty<string>(), true, ct => Inner.RemoveAsync(key, ct));

        return TryBuffer(change) ? ValueTask.CompletedTask : Inner.RemoveAsync(key, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(IEnumerable<string>? keys, CancellationToken cancellationToken = default)
    {
        string[] keyArray = keys is null ? [] : [.. keys];
        PendingChange[] changes =
        [
            .. keyArray.Select(key => new PendingChange(
                key,
                null,
                Array.Empty<string>(),
                true,
                ct => Inner.RemoveAsync(key, ct))),
        ];

        return TryBuffer(changes) ? ValueTask.CompletedTask : Inner.RemoveAsync(keyArray, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<string> tagArray = tags.ToArray();
        PendingChange change = new(null, null, tagArray, true, ct => Inner.RemoveByTagAsync(tagArray, ct));

        return TryBuffer(change) ? ValueTask.CompletedTask : Inner.RemoveByTagAsync(tagArray, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        return RemoveByTagAsync([tag], cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // drop whatever is still buffered; the lock is not disposed, a scoped instance may still be used by an
        // in-flight flow and must then keep working as a plain pass-through
        Rollback();
    }

    /// <summary>
    ///     Appends the changes to the buffer when a transaction is open. The state check and the mutation share one
    ///     critical section, so a change is either buffered or applied for real, never dropped in between.
    /// </summary>
    /// <returns><see langword="true" /> if the changes got buffered, otherwise they must be applied immediately.</returns>
    private bool TryBuffer(params PendingChange[] changes)
    {
        _pendingLock.EnterWriteLock();
        try
        {
            if (!_isOpen)
            {
                return false;
            }

            _pending.AddRange(changes);
            return true;
        }
        finally
        {
            _pendingLock.ExitWriteLock();
        }
    }

    /// <summary>Resolves the result the buffered changes give for <paramref name="key" />, if they know the key.</summary>
    private bool TryGetShadowedResult(string key, out CacheTryGetResult<object?> result)
    {
        bool known = false;
        bool exists = false;
        object? value = null;
        IReadOnlyCollection<string>? tags = null;

        _pendingLock.EnterReadLock();
        try
        {
            foreach (PendingChange change in _pending)
            {
                // a key based change affects the key directly, a tag based change only while it covers the tags we know of.
                bool affectsKey = change.Key is not null
                    ? string.Equals(change.Key, key, StringComparison.Ordinal)
                    : tags != null && Intersects(tags, change.Tags);

                if (!affectsKey)
                {
                    continue;
                }

                known = true;
                exists = !change.IsRemove;
                value = change.Value;
                tags = change.Tags;
            }
        }
        finally
        {
            _pendingLock.ExitReadLock();
        }

        result = new(exists, value);
        return known;
    }

    private static bool Intersects(IReadOnlyCollection<string> left, IReadOnlyCollection<string>? right)
    {
        return right != null && left.Any(tag => right.Contains(tag, StringComparer.Ordinal));
    }

    /// <summary>A write operation that is not applied to the underlying cache yet.</summary>
    private sealed record PendingChange
    (
        string? Key,
        object? Value,
        IReadOnlyCollection<string> Tags,
        bool IsRemove,
        Func<CancellationToken, ValueTask> Apply
    );
}
