using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.Caching;

/// <summary>Declares options for <see cref="ICache" />.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Public options type for ICache: HybridCacheProxy consumes the Expiration getter (ToHybridCacheEntryOptions maps it onto HybridCacheEntryOptions); the init accessor is the public write surface for callers constructing cache-entry options.")]
public class CacheEntryOptions
{
    /// <summary>The overall cache duration of this entry, passed to the backend distributed cache.</summary>
    public TimeSpan? Expiration { get; init; }
}
