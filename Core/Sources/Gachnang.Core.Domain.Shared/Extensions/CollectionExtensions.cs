using System.Runtime.CompilerServices;

namespace Gachnang.Core.Extensions;

/// <summary>
///     Extension methods for <see cref="ICollection{T}" /> like <see cref="IList{T}" /> and
///     <see cref="IReadOnlyList{T}" />.
/// </summary>
public static class CollectionExtensions
{
    /// <summary>
    ///     Attempts to find the index of the first element in the specified range of the collection that matches the
    ///     given predicate.
    /// </summary>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    /// <param name="source">The collection to search for a matching element.</param>
    /// <param name="match">The predicate that defines the conditions of the element to search for. Cannot be null.</param>
    /// <param name="index">
    ///     When this method returns, contains the zero-based index of the first matching element if found;
    ///     otherwise, -1.
    /// </param>
    /// <returns>true if a matching element is found within the specified range; otherwise, false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryFindIndex<T>(this ICollection<T> source, Predicate<T> match, out int index)
    {
        return source.TryFindIndex(0, match, out index);
    }

    /// <summary>
    ///     Attempts to find the index of the first element in the specified range of the collection that matches the
    ///     given predicate.
    /// </summary>
    /// <remarks>
    ///     The search is performed over the range of elements starting at <paramref name="startIndex" />. If no element
    ///     matches the predicate, <paramref name="index" /> is set to -1 and the method returns false.
    /// </remarks>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    /// <param name="source">The collection to search for a matching element.</param>
    /// <param name="startIndex">The zero-based index at which to begin searching. Must be within the bounds of the collection.</param>
    /// <param name="match">The predicate that defines the conditions of the element to search for. Cannot be null.</param>
    /// <param name="index">
    ///     When this method returns, contains the zero-based index of the first matching element if found;
    ///     otherwise, -1.
    /// </param>
    /// <returns>true if a matching element is found within the specified range; otherwise, false.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="startIndex" /> is less than zero or greater
    ///     than the number of elements in the collection.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryFindIndex<T>(this ICollection<T> source, int startIndex, Predicate<T> match, out int index)
    {
        return source.TryFindIndex(startIndex, source.Count - startIndex, match, out index);
    }

    /// <summary>
    ///     Attempts to find the index of the first element in the specified range of the collection that matches the
    ///     given predicate.
    /// </summary>
    /// <remarks>
    ///     The search is performed over the range of elements starting at <paramref name="startIndex" /> and spanning
    ///     <paramref name="count" /> elements. If no element matches the predicate, <paramref name="index" /> is set to -1 and
    ///     the method returns false.
    /// </remarks>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    /// <param name="source">The collection to search for a matching element.</param>
    /// <param name="startIndex">The zero-based index at which to begin searching. Must be within the bounds of the collection.</param>
    /// <param name="count">
    ///     The number of elements to search, starting from <paramref name="startIndex" />. Must be
    ///     non-negative and the range must not exceed the bounds of the collection.
    /// </param>
    /// <param name="match">The predicate that defines the conditions of the element to search for. Cannot be null.</param>
    /// <param name="index">
    ///     When this method returns, contains the zero-based index of the first matching element if found;
    ///     otherwise, -1.
    /// </param>
    /// <returns>true if a matching element is found within the specified range; otherwise, false.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="startIndex" /> is less than zero or greater
    ///     than the number of elements in the collection, or when <paramref name="count" /> is less than zero or the range
    ///     specified by <paramref name="startIndex" /> and <paramref name="count" /> exceeds the bounds of the collection.
    /// </exception>
    public static bool TryFindIndex<T>(
        this ICollection<T> source,
        int startIndex,
        int count,
        Predicate<T> match,
        out int index)
    {
        if ((uint)startIndex > (uint)source.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(startIndex));
        }

        if (count < 0 || startIndex > source.Count - count)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        int endIndex = startIndex + count;
        for (int i = startIndex; i < endIndex; i++)
        {
            if (match(source.ElementAt(i)))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }
}
