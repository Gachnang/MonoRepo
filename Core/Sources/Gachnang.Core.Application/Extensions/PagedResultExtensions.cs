using Gachnang.Core.Pagination;

namespace Gachnang.Core.Extensions;

/// <summary>Extension methods for <see cref="PagedResult{TData}" />.</summary>
public static class PagedResultExtensions
{
    /// <summary>
    ///     Maps the data in the current <see cref="PagedResult{TData}" /> to a new <see cref="PagedResult{TMapped}" />
    ///     using the specified mapping function.
    /// </summary>
    /// <typeparam name="TMapped">The type of the elements in the resulting <see cref="PagedResult{TMapped}" />.</typeparam>
    /// <typeparam name="TData">The type of the elements in the source <see cref="PagedResult{TData}" />.</typeparam>
    /// <param name="source">The source <see cref="PagedResult{TData}" /> to map from.</param>
    /// <param name="mapFunc">
    ///     A function that maps an element of type <typeparamref name="TData" /> to an element of type
    ///     <typeparamref
    ///         name="TMapped" />
    ///     .
    /// </param>
    public static PagedResult<TMapped> Map<TMapped, TData>(this PagedResult<TData> source, Func<TData, TMapped> mapFunc)
    {
        return new() { Data = source.Data.Select(mapFunc).ToList(), TotalCount = source.TotalCount };
    }
}
