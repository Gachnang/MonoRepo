namespace Gachnang.Core.Caching;

/// <summary>Declares options for <see cref="ICache" />.</summary>
public class CacheEntryOptions
{
    /// <summary>The overall cache duration of this entry, passed to the backend distributed cache.</summary>
    public TimeSpan? Expiration { get; init; }
}