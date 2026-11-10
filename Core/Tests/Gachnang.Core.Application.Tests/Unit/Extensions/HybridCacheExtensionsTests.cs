using Microsoft.Extensions.Caching.Hybrid;
using NSubstitute;
using Gachnang.Core.Extensions;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Extension method tests for <see cref="HybridCacheExtensions" />.</summary>
public class HybridCacheExtensionsTests
{
    private readonly HybridCacheEntryFlags _flags = HybridCacheEntryFlags.DisableLocalCacheWrite |
                                                    HybridCacheEntryFlags.DisableDistributedCacheWrite;

    /// <summary>
    ///     Tests that <see cref="HybridCacheExtensions.ExistsAsync" /> returns <see langword="true" /> when the key
    ///     exists in the cache.
    /// </summary>
    [Fact(DisplayName = "ExistsAsync_WhenKeyExists_ShouldReturnTrue")]
    public async Task ExistsAsync_WhenKeyExists_ShouldReturnTrue_Async()
    {
        // Arrange
        const string key = "test-key";
        const string expectedValue = "test-value";

        HybridCache cache = GetHybridCache_KeyExist<object, string>(_flags, expectedValue);

        // Act
        bool exists = await cache.ExistsAsync(key);

        // Assert
        Assert.True(exists);
    }

    /// <summary>
    ///     Tests that <see cref="HybridCacheExtensions.ExistsAsync" /> returns <see langword="false" /> when the key does
    ///     not exist in the cache.
    /// </summary>
    [Fact(DisplayName = "ExistsAsync_WhenKeyDoesNotExist_ShouldReturnFalse")]
    public async Task ExistsAsync_WhenKeyDoesNotExist_ShouldReturnFalse_Async()
    {
        // Arrange
        const string key = "test-key";

        HybridCache cache = GetHybridCache_KeyDoesNotExist<object, object>(_flags);

        // Act
        bool exists = await cache.ExistsAsync(key);

        // Assert
        Assert.False(exists);
    }

    /// <summary>
    ///     Tests that <see cref="HybridCacheExtensions.TryGetValueAsync{T}" /> returns <see langword="true" /> and the
    ///     expected string value when the key exists.
    /// </summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValueAsString")]
    public async Task TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValueAsString_Async()
    {
        // Arrange
        const string key = "test-key";
        const string expectedValue = "test-value";

        HybridCache cache = GetHybridCache_KeyExist<object, string>(_flags, expectedValue);

        // Act
        (bool exists, string? value) = await cache.TryGetValueAsync<string>(key);

        // Assert
        Assert.True(exists);
        Assert.Equal(expectedValue, value);
    }

    /// <summary>
    ///     Tests that <see cref="HybridCacheExtensions.TryGetValueAsync{T}" /> returns <see langword="true" /> and the
    ///     expected integer value when the key exists.
    /// </summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValueAsInteger")]
    public async Task TryGetValueAsync_WhenKeyExists_ShouldReturnTrueAndValueAsInteger_Async()
    {
        // Arrange
        const string key = "test-key";
        const int expectedValue = 5;

        HybridCache cache = GetHybridCache_KeyExist<object, int>(_flags, expectedValue);

        // Act
        (bool exists, int value) = await cache.TryGetValueAsync<int>(key);

        // Assert
        Assert.True(exists);
        Assert.Equal(expectedValue, value);
    }

    /// <summary>
    ///     Tests that <see cref="HybridCacheExtensions.TryGetValueAsync{T}" /> returns <see langword="true" /> and
    ///     <see langword="null" /> when the key exists but the value is <see langword="null" />.
    /// </summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenKeyExistsButValueIsNull_ShouldReturnTrueAndNullValue")]
    public async Task TryGetValueAsync_WhenKeyExistsButValueIsNull_ShouldReturnTrueAndNullValue_Async()
    {
        // Arrange
        const string key = "test-key";

        HybridCache cache = GetHybridCache_KeyExist<object, int?>(_flags, null);

        // Act
        (bool exists, int? value) = await cache.TryGetValueAsync<int?>(key);

        // Assert
        Assert.True(exists);
        Assert.Null(value);
    }

    /// <summary>
    ///     Tests that <see cref="HybridCacheExtensions.TryGetValueAsync{T}" /> returns <see langword="false" /> and
    ///     <see langword="null" /> when the key does not exist.
    /// </summary>
    [Fact(DisplayName = "TryGetValueAsync_WhenKeyDoesNotExist_ShouldReturnFalseAndNull")]
    public async Task TryGetValueAsync_WhenKeyDoesNotExist_ShouldReturnFalseAndNull_Async()
    {
        // Arrange
        const string key = "test-key";

        HybridCache cache = GetHybridCache_KeyDoesNotExist<object, string>(_flags);

        // Act
        (bool exists, string? value) = await cache.TryGetValueAsync<string>(key);

        // Assert
        Assert.False(exists);
        Assert.Null(value);
    }

    private static HybridCache GetHybridCache_KeyDoesNotExist<TState, T>(HybridCacheEntryFlags flags)
    {
        HybridCache? cache = Substitute.For<HybridCache>();
#pragma warning disable CA2012, IDE0079 // Use ValueTasks correctly: We want to test the actual invocation of the factory 
        cache
            .GetOrCreateAsync(
                Arg.Any<string>(),
                Arg.Any<TState>(),
                Arg.Any<Func<TState, CancellationToken, ValueTask<T>>>(),
                Arg.Is<HybridCacheEntryOptions>(value => value.Flags == flags),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
#pragma warning restore CA2012, IDE0079
            .Returns(x =>
                x
                    .ArgAt<Func<TState, CancellationToken, ValueTask<T>>>(2)
                    .Invoke(x.ArgAt<TState>(1), x.ArgAt<CancellationToken>(5)));

        return cache;
    }

    private static HybridCache GetHybridCache_KeyExist<TState, T>(HybridCacheEntryFlags flags, T value)
    {
        HybridCache? cache = Substitute.For<HybridCache>();
        cache
            .GetOrCreateAsync(
                Arg.Any<string>(),
                Arg.Any<TState>(),
                Arg.Any<Func<TState, CancellationToken, ValueTask<T>>>(),
                Arg.Is<HybridCacheEntryOptions>(v => v.Flags == flags),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(_ => value);

        return cache;
    }
}