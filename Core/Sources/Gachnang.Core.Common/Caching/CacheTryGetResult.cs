using System.Runtime.InteropServices;

namespace Gachnang.Core.Caching;

/// <summary>The result of <see cref="ICache.TryGetValueAsync{T}" />.</summary>
/// <typeparam name="T">The type of the value of the cache entry.</typeparam>
[StructLayout(LayoutKind.Auto)]
public readonly struct CacheTryGetResult<T>
{
    /// <summary>Initializes a new instance of the <see cref="CacheTryGetResult{T}" /> struct.</summary>
    /// <param name="exists">Indicates whether the cache entry exists.</param>
    /// <param name="value">The value of the cache entry, if it exists.</param>
    public CacheTryGetResult(bool exists, T? value)
    {
        Exists = exists;
        Value = value;
    }

    /// <summary>Value to determine if the cache entry was found.</summary>
    public bool Exists { get; }

    /// <summary>The value of the cache entry.</summary>
    public T? Value { get; }

    /// <summary>Implicitly returns <see cref="Value" />.</summary>
    /// <param name="cacheTryGetResult">The cache entry to get its <see cref="Value" /> Implicitly.</param>
    public static implicit operator T?(CacheTryGetResult<T> cacheTryGetResult)
    {
        return cacheTryGetResult.Value;
    }

    /// <summary>Implicitly returns <see cref="Exists" />.</summary>
    /// <param name="cacheTryGetResult">The cache entry to get its <see cref="Exists" /> Implicitly.</param>
    public static implicit operator bool(CacheTryGetResult<T> cacheTryGetResult)
    {
        return cacheTryGetResult.Exists;
    }

    /// <summary>Allows deconstructing.</summary>
    /// <param name="exists">
    ///     <see cref="Exists" />
    /// </param>
    /// <param name="value">
    ///     <see cref="Value" />
    /// </param>
    public void Deconstruct(out bool exists, out T? value)
    {
        exists = Exists;
        value = Value;
    }
}
