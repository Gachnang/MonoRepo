namespace Gachnang.Core.Pagination;

/// <summary>Represents a pagination result.</summary>
/// <typeparam name="TData">The type of the data.</typeparam>
public sealed class PagedResult<TData>
{
    /// <summary>Initializes a new instance of the <see cref="PagedResult{TData}" /> class.</summary>
    public PagedResult() { }

    /// <summary>Initializes a new instance of the <see cref="PagedResult{TData}" /> class.</summary>
    /// <param name="totalCount">The total count of all items.</param>
    /// <param name="data">The data of the requested page.</param>
    public PagedResult(long totalCount, IReadOnlyList<TData> data)
    {
        TotalCount = totalCount;
        Data = data;
    }

    /// <summary>Gets or sets the data of the requested page.</summary>
    public IReadOnlyList<TData> Data { get; init; } = [];

    /// <summary>
    ///     Gets or sets the total count of all items.
    ///     <para>
    ///         This is not the count of the items in the current page, but of all items in the data source. Used to
    ///         calculate the number of pages.
    ///     </para>
    /// </summary>
    public long TotalCount { get; init; }
}
