using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Caching;
using Gachnang.Core.Persistence;

namespace Gachnang.Core.Unit.Caching;

/// <summary>Tests for <see cref="TransactionalCache" />.</summary>
public class TransactionalCacheTests : IDisposable
{
    private readonly CacheMock _inner = new();
    private readonly TransactionalCache _sut;

    /// <summary>Initializes a new instance of the <see cref="TransactionalCacheTests" /> class.</summary>
    public TransactionalCacheTests()
    {
        _sut = new(_inner);
    }

    /// <summary>Tests that a write is forwarded at once while no transaction is open.</summary>
    [Fact(DisplayName = "SetAsync_WhenClosed_AppliesImmediately")]
    public async Task SetAsync_WhenClosed_AppliesImmediately_Async()
    {
        // Act
        await _sut.SetAsync("key", "value");

        // Assert
        Assert.Equal(1, _inner.Count);
        Assert.True(await _sut.ExistsAsync("key"));
    }

    /// <summary>Tests that a write stays buffered until the changes are saved.</summary>
    [Fact(DisplayName = "SetAsync_WhenOpen_IsBufferedUntilSaved")]
    public async Task SetAsync_WhenOpen_IsBufferedUntilSaved_Async()
    {
        // Arrange
        _sut.Begin();

        // Act
        await _sut.SetAsync("key", "value");

        // Assert
        Assert.Equal(0, _inner.Count);
        Assert.True(_sut.IsOpen);

        // Act + Assert: applying the buffer makes it visible in the inner cache
        await _sut.SaveChangesAsync();
        Assert.False(_sut.IsOpen);
        Assert.Equal(1, _inner.Count);
        Assert.Equal("value", (await _sut.TryGetValueAsync<string>("key")).Value);
    }

    /// <summary>
    ///     Tests that a change whose inner write fails stays buffered for the next flush instead of being lost: an
    ///     invalidation that vanished silently would leave the cache stale until the entry expires on its own.
    /// </summary>
    [Fact(DisplayName = "SaveChangesAsync_WhenApplyingFails_KeepsTheChangeForTheNextFlush")]
    public async Task SaveChangesAsync_WhenApplyingFails_KeepsTheChangeForTheNextFlush_Async()
    {
        // Arrange
        _sut.Begin();
        await _sut.SetAsync("key", "value");
        _inner.FailKey = "key";

        // Act + Assert: the failure is still reported to whoever flushes the transaction
        await Assert.ThrowsAsync<AggregateException>(() => _sut.SaveChangesAsync().AsTask());
        Assert.Equal(0, _inner.Count);

        // Act: with a healthy inner cache the next flush applies what stayed buffered.
        _inner.FailKey = null;
        _sut.Begin();
        await _sut.SaveChangesAsync();

        // Assert
        Assert.Equal(1, _inner.Count);
        Assert.Equal("value", (await _sut.TryGetValueAsync<string>("key")).Value);
    }

    /// <summary>Tests that a buffered write is readable before it gets applied.</summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenOpen_ReturnsBufferedValue")]
    public async Task TryGetValueAsync_WhenOpen_ReturnsBufferedValue_Async()
    {
        await _sut.SetAsync("key", "old");

        _sut.Begin();
        await _sut.SetAsync("key", "new");

        (bool exists, string? value) = await _sut.TryGetValueAsync<string>("key");
        Assert.True(exists);
        Assert.Equal("new", value);
    }

    /// <summary>Tests that a key nobody wrote through the proxy is still read from the inner cache.</summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenOpen_FallsThroughToInnerCache")]
    public async Task TryGetValueAsync_WhenOpen_FallsThroughToInnerCache_Async()
    {
        await _sut.SetAsync("committed", "value");

        _sut.Begin();

        (bool exists, string? value) = await _sut.TryGetValueAsync<string>("committed");
        Assert.True(exists);
        Assert.Equal("value", value);
    }

    /// <summary>Tests that a buffered removal hides the committed value and is applied on save.</summary>
    [Fact(DisplayName = "RemoveAsync_WhenOpen_ShadowsReadAndAppliesOnSave")]
    public async Task RemoveAsync_WhenOpen_ShadowsReadAndAppliesOnSave_Async()
    {
        await _sut.SetAsync("key", "value");

        _sut.Begin();
        await _sut.RemoveAsync("key");

        Assert.False(await _sut.ExistsAsync("key"));

        await _sut.SaveChangesAsync();
        Assert.Equal(0, _inner.Count);
    }

    /// <summary>Tests that the enumerable removal overload buffers every single key.</summary>
    [Fact(DisplayName = "RemoveAsync_WithKeys_RemovesAllOfThem")]
    public async Task RemoveAsync_WithKeys_RemovesAllOfThem_Async()
    {
        await _sut.SetAsync("one", 1);
        await _sut.SetAsync("two", 2);

        _sut.Begin();
        await _sut.RemoveAsync(["one", "two"]);
        Assert.Equal(2, _inner.Count);

        await _sut.SaveChangesAsync();
        Assert.Equal(0, _inner.Count);
    }

    /// <summary>Tests that the last buffered write for a key wins and the buffer keeps its order.</summary>
    [Fact(DisplayName = "SaveChangesAsync_AppliesBufferedChangesInOrder")]
    public async Task SaveChangesAsync_AppliesBufferedChangesInOrder_Async()
    {
        _sut.Begin();
        await _sut.SetAsync("key", "first");
        await _sut.RemoveAsync("key");
        await _sut.SetAsync("key", "last");

        await _sut.SaveChangesAsync();

        Assert.Equal(1, _inner.Count);
        Assert.Equal("last", (await _inner.TryGetValueAsync<string>("key")).Value);
    }

    /// <summary>Tests that a buffered tag removal shadows keys written through the proxy.</summary>
    [Fact(DisplayName = "RemoveByTag_WhenOpen_ShadowsKeysWrittenThroughTheProxy")]
    public async Task RemoveByTag_WhenOpen_ShadowsKeysWrittenThroughTheProxy_Async()
    {
        string[] tags = ["tag"];

        _sut.Begin();
        await _sut.SetAsync("key", "value", tags: tags);
        await _sut.RemoveByTagAsync(tags);

        Assert.False(await _sut.ExistsAsync("key"));

        await _sut.SaveChangesAsync();
        Assert.Equal(0, _inner.Count);
    }

    /// <summary>Tests that a buffered value of another type is reported as a miss instead of a hit carrying the default.</summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenBufferedTypeDiffers_ReportsAMiss")]
    public async Task TryGetValueAsync_WhenBufferedTypeDiffers_ReportsAMiss_Async()
    {
        _sut.Begin();
        await _sut.SetAsync("key", 42);

        CacheTryGetResult<string> result = await _sut.TryGetValueAsync<string>("key");

        Assert.False(result.Exists);
        Assert.Null(result.Value);
    }

    /// <summary>Tests that a foreign buffered type lets the factory run instead of serving the wrong value.</summary>
    [Fact(DisplayName = "GetOrCreateAsync_WhenBufferedTypeDiffers_RunsTheFactory")]
    public async Task GetOrCreateAsync_WhenBufferedTypeDiffers_RunsTheFactory_Async()
    {
        _sut.Begin();
        await _sut.SetAsync("key", 42);

        string value = await _sut.GetOrCreateAsync("key", _ => ValueTask.FromResult("fresh"));

        Assert.Equal("fresh", value);
    }

    /// <summary>Tests that a null key collection is treated as empty instead of throwing.</summary>
    [Fact(DisplayName = "RemoveAsync_WithNullKeys_DoesNothing")]
    public async Task RemoveAsync_WithNullKeys_DoesNothing_Async()
    {
        await _sut.SetAsync("key", "value");

        await _sut.RemoveAsync((IEnumerable<string>)null!);

        Assert.True(await _sut.ExistsAsync("key"));
    }

    /// <summary>Tests that a rollback discards everything that was buffered.</summary>
    [Fact(DisplayName = "Rollback_DiscardsBufferedChanges")]
    public async Task Rollback_DiscardsBufferedChanges_Async()
    {
        _sut.Begin();
        await _sut.SetAsync("key", "value");

        _sut.Rollback();

        Assert.False(_sut.IsOpen);
        Assert.Equal(0, _inner.Count);
        Assert.False(await _sut.ExistsAsync("key"));
    }

    /// <summary>Tests that disposing discards everything that is still buffered.</summary>
    [Fact(DisplayName = "Dispose_DiscardsBufferedChanges")]
    public async Task Dispose_DiscardsBufferedChanges_Async()
    {
        _sut.Begin();
        await _sut.SetAsync("key", "value");

        // Act
        _sut.Dispose();

        // Assert
        Assert.False(_sut.IsOpen);
        Assert.Equal(0, _inner.Count);

        // the instance still works as a plain pass-through afterwards
        await _sut.SetAsync("key", "value");
        Assert.Equal(1, _inner.Count);
    }

    /// <summary>Tests that one failing change does not drop the others and the failures surface.</summary>
    [Fact(DisplayName = "SaveChangesAsync_WhenAChangeFails_AggregatesTheFailures")]
    public async Task SaveChangesAsync_WhenAChangeFails_AggregatesTheFailures_Async()
    {
        _sut.Begin();
        await _sut.SetAsync("bad", "value");
        await _sut.SetAsync("good", "value");
        _inner.FailKey = "bad";

        AggregateException exception
            = await Assert.ThrowsAsync<AggregateException>(() => _sut.SaveChangesAsync().AsTask());

        Assert.Single(exception.InnerExceptions);
        Assert.Equal(1, _inner.Count);
        Assert.True(await _sut.ExistsAsync("good"));
    }

    /// <summary>
    ///     Tests that flushing does not hold the pending lock while it waits for the inner cache. The lock is thread
    ///     affine: releasing it from a continuation would throw and leave it held forever, blocking every later operation.
    /// </summary>
    [Fact(DisplayName = "SaveChangesAsync_WhenInnerAppliesAsynchronously_DoesNotHoldTheLock")]
    [SuppressMessage(
        "ReSharper",
        "S5034",
        Justification
            = "The SaveChangesAsync ValueTask is consumed exactly once via AsTask; the WaitAsync timeout deliberately guards against a flush deadlock (the thread-affine pending lock under test), which would otherwise hang the test run instead of failing it.")]
    public async Task SaveChangesAsync_WhenInnerAppliesAsynchronously_DoesNotHoldTheLock_Async()
    {
        // Arrange: a write that only finishes on a continuation, like the distributed cache does
        _inner.WriteDelay = TimeSpan.FromMilliseconds(20);

        _sut.Begin();
        await _sut.SetAsync("key", "value");
        await _sut.RemoveByTagAsync(["tag"]);

        // Act + Assert: the flush completes without throwing and applied everything
        await _sut.SaveChangesAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, _inner.Count);

        // Assert: no lock stayed held, so a further transaction and a rollback from another thread still go through
        _sut.Begin();
        await _sut.SetAsync("key", "other");
        await _sut.SaveChangesAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("other", (await _sut.TryGetValueAsync<string>("key")).Value);

        await Task.Run(_sut.Rollback).WaitAsync(TimeSpan.FromSeconds(5));
    }

    /// <summary>
    ///     Tests that a buffered tag removal does not shadow an entry committed before the transaction; it stays readable
    ///     until the flush applies it.
    /// </summary>
    [Fact(DisplayName = "RemoveByTag_WhenOpen_ShadowsNothingBeforeTheFlush")]
    public async Task RemoveByTag_WhenOpen_ShadowsNothingBeforeTheFlush_Async()
    {
        await _sut.SetAsync("committed", "value", tags: ["tag"]);

        _sut.Begin();
        await _sut.RemoveByTagAsync(["tag"]);

        Assert.True(await _sut.ExistsAsync("committed"));

        await _sut.SaveChangesAsync();
        Assert.False(await _sut.ExistsAsync("committed"));
    }

    /// <summary>Tests that a buffered null counts as an existing value, so the factory is not called again.</summary>
    [Fact(DisplayName = "GetOrCreateAsync_WhenOpen_ServesBufferedNull")]
    public async Task GetOrCreateAsync_WhenOpen_ServesBufferedNull_Async()
    {
        int calls = 0;

        _sut.Begin();
        await _sut.SetAsync<long?>("key", null);

        long? value = await _sut.GetOrCreateAsync(
            "key",
            _ =>
            {
                calls++;
                return ValueTask.FromResult((long?)7);
            });

        Assert.Null(value);
        Assert.Equal(0, calls);
    }

    /// <summary>Tests that beginning a second transaction is refused.</summary>
    [Fact(DisplayName = "Begin_WhenAlreadyOpen_Throws")]
    public void Begin_WhenAlreadyOpen_Throws()
    {
        _sut.Begin();

        Assert.Throws<InvalidOperationException>(() => _sut.Begin());
    }

    /// <summary>Tests that a save without an open transaction does nothing.</summary>
    [Fact(DisplayName = "SaveChangesAsync_WhenClosed_DoesNothing")]
    public async Task SaveChangesAsync_WhenClosed_DoesNothing_Async()
    {
        await _sut.SaveChangesAsync();

        Assert.False(_sut.IsOpen);
    }

    /// <summary>
    ///     Tests that the factory of
    ///     <see
    ///         cref="ICache.GetOrCreateAsync{T}(string, Func{CancellationToken, ValueTask{T}}, CacheEntryOptions?, IEnumerable{string}?, CancellationToken)" />
    ///     runs only once.
    /// </summary>
    [Fact(DisplayName = "GetOrCreateAsync_WhenClosed_RunsTheFactoryOnlyOnce")]
    public async Task GetOrCreateAsync_WhenClosed_RunsTheFactoryOnlyOnce_Async()
    {
        int calls = 0;

        string First()
        {
            calls++;
            return "value";
        }

        string Second()
        {
            calls++;
            return "other";
        }

        string first = await _sut.GetOrCreateAsync("key", _ => ValueTask.FromResult(First()));
        string second = await _sut.GetOrCreateAsync("key", _ => ValueTask.FromResult(Second()));

        Assert.Equal("value", first);
        Assert.Equal("value", second);
        Assert.Equal(1, calls);
    }

    /// <summary>Tests that a value created inside a transaction is buffered and served from the buffer afterwards.</summary>
    [Fact(DisplayName = "GetOrCreateAsync_WhenOpen_BufferesTheCreatedValue")]
    public async Task GetOrCreateAsync_WhenOpen_BufferesTheCreatedValue_Async()
    {
        int calls = 0;

        _sut.Begin();

        string first = await _sut.GetOrCreateAsync(
            "key",
            _ =>
            {
                calls++;
                return ValueTask.FromResult("value");
            });
        string second = await _sut.GetOrCreateAsync(
            "key",
            _ =>
            {
                calls++;
                return ValueTask.FromResult("other");
            });

        Assert.Equal("value", first);
        Assert.Equal("value", second);
        Assert.Equal(1, calls);
        Assert.Equal(0, _inner.Count);

        await _sut.SaveChangesAsync();
        Assert.Equal(1, _inner.Count);
    }

    /// <summary>Tests that writes buffered from multiple threads all get applied on save.</summary>
    [Fact(DisplayName = "SetAsync_FromMultipleThreads_AreAllBufferedAndApplied")]
    public async Task SetAsync_FromMultipleThreads_AreAllBufferedAndApplied_Async()
    {
        _sut.Begin();

        await Task.WhenAll(
            Enumerable.Range(0, 50).Select(i => Task.Run(async () => await _sut.SetAsync($"key{i}", i))).ToArray());

        Assert.Equal(0, _inner.Count);

        await _sut.SaveChangesAsync();

        Assert.Equal(50, _inner.Count);
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(i, (await _sut.TryGetValueAsync<int>($"key{i}")).Value);
        }
    }

    /// <summary>Disposes the transactional cache under test.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the transactional cache under test.</summary>
    /// <param name="disposing">A value indicating whether managed and unmanaged resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _sut.Dispose();
        }
    }
}
