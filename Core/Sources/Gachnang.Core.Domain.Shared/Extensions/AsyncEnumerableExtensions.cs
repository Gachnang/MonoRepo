#if !NET10_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="IAsyncEnumerable{T}" />.</summary>
public static class AsyncEnumerableExtensions
{
    /// <summary>Filters a sequence of values based on a predicate.</summary>
    /// <param name="source">The <see cref="IAsyncEnumerable{T}" /> to filter.</param>
    /// <param name="predicate">A function to test each source element for a condition.</param>
    public static async IAsyncEnumerable<T> WhereAsync<T>(this IAsyncEnumerable<T> source, Func<T, bool> predicate)
    {
        await foreach (T element in source)
        {
            if (predicate(element))
            {
                yield return element;
            }
        }
    }
}
