using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Types;
using Microsoft.EntityFrameworkCore;

// ReSharper disable UnusedMember.Global  Reason: Core-Library
// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.Extensions;

/// <summary>Extension methods for <see cref="IQueryable{T}" />.</summary>
public static class QueryableExtensions
{
    /// <summary>Used for paging. Can be used as an alternative to Skip(...).Take(...) chaining.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IQueryable<T> PageBy<T>(this IQueryable<T> query, int? skip = null, int? take = null)
    {
        return query.Skip(skip ?? PagedRequest.SkipDefault).Take(take ?? PagedRequest.TakeDefault);
    }

    /// <summary>Used for paging and ordering.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IQueryable<T> PageAndOrderBy<T>(
        this IQueryable<T> query,
        out bool isOrdered,
        PagedRequest? request = null)
    {
        return query
            .OrderBy(
                request?.SortOrder is not null ? new OrderString(request.SortOrder) : (OrderString?)null,
                out isOrdered)
            .PageBy(request?.Skip, request?.Take);
    }

    /// <summary>Used for paging and ordering.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IQueryable<TSource> PageAndOrderBy<TSource, TKey>(
        this IQueryable<TSource> filteredQuery,
        Expression<Func<TSource, TKey>> fallbackOrder,
        PagedRequest? request = null)
    {
        IQueryable<TSource> query = filteredQuery.OrderBy(
            request?.SortOrder is not null ? new OrderString(request.SortOrder) : (OrderString?)null,
            out bool isOrdered);
        if (!isOrdered)
        {
            query = query.OrderBy(fallbackOrder);
        }

        return query.PageBy(request?.Skip, request?.Take);
    }

    /// <summary>Used for paging and ordering.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IQueryable<TSource> PageAndOrderByDescending<TSource, TKey>(
        this IQueryable<TSource> filteredQuery,
        Expression<Func<TSource, TKey>> fallbackOrder,
        PagedRequest? request = null)
    {
        IQueryable<TSource> query = filteredQuery.OrderBy(
            request?.SortOrder is not null ? new OrderString(request.SortOrder) : (OrderString?)null,
            out bool isOrdered);
        if (!isOrdered)
        {
            query = query.OrderByDescending(fallbackOrder);
        }

        return query.PageBy(request?.Skip, request?.Take);
    }

    /// <summary>
    ///     Asynchronously retrieves a paginated result from the specified query, applying ordering and pagination based
    ///     on the provided parameters.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements in the query.</typeparam>
    /// <typeparam name="TKey">The type of the key used for ordering.</typeparam>
    /// <param name="filteredQuery">The already filtered query to be paginated and ordered.</param>
    /// <param name="fallbackOrder">
    ///     The fallback expression used for ordering in ascending order if no specific order is
    ///     provided in <paramref name="request" />.
    /// </param>
    /// <param name="request">The pagination and sorting request containing parameters such as skip, take, and sort order.</param>
    /// <param name="cancellationToken">The cancellation token to observe while waiting for the task to complete.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static async Task<PagedResult<TSource>> GetPagedResultAsync<TSource, TKey>(
        this IQueryable<TSource> filteredQuery,
        Expression<Func<TSource, TKey>> fallbackOrder,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return new(
            await filteredQuery.LongCountAsync(cancellationToken),
            await filteredQuery.PageAndOrderBy(fallbackOrder, request).ToListAsync(cancellationToken));
    }

    /// <summary>
    ///     Asynchronously retrieves a paginated result from the specified query, applying ordering and pagination based
    ///     on the provided parameters.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements in the query.</typeparam>
    /// <typeparam name="TKey">The type of the key used for ordering.</typeparam>
    /// <param name="filteredQuery">The already filtered query to be paginated and ordered.</param>
    /// <param name="fallbackOrder">
    ///     The fallback expression used for ordering in descending order if no specific order is
    ///     provided in <paramref name="request" />.
    /// </param>
    /// <param name="request">The pagination and sorting request containing parameters such as skip, take, and sort order.</param>
    /// <param name="cancellationToken">The cancellation token to observe while waiting for the task to complete.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static async Task<PagedResult<TSource>> GetPagedResultDescendingAsync<TSource, TKey>(
        this IQueryable<TSource> filteredQuery,
        Expression<Func<TSource, TKey>> fallbackOrder,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return new(
            await filteredQuery.LongCountAsync(cancellationToken),
            await filteredQuery.PageAndOrderByDescending(fallbackOrder, request).ToListAsync(cancellationToken));
    }

    /// <summary>Filters a <see cref="IQueryable{T}" /> by given predicate if given condition is true.</summary>
    /// <param name="query">Queryable to apply filtering</param>
    /// <param name="condition">A boolean value</param>
    /// <param name="predicate">Predicate to filter the query</param>
    /// <returns>Filtered or not filtered query based on <paramref name="condition" /></returns>
    public static IQueryable<T> WhereIf<T>(
        this IQueryable<T> query,
        bool condition,
        Expression<Func<T, bool>> predicate)
    {
        return condition ? query.Where(predicate) : query;
    }

    /// <summary>Filters a <see cref="IQueryable{T}" /> by given predicate if given condition is true.</summary>
    /// <param name="query">Queryable to apply filtering</param>
    /// <param name="condition">A boolean value</param>
    /// <param name="predicate">Predicate to filter the query</param>
    /// <returns>Filtered or not filtered query based on <paramref name="condition" /></returns>
    public static IQueryable<T> WhereIf<T>(
        this IQueryable<T> query,
        bool condition,
        Expression<Func<T, int, bool>> predicate)
    {
        return condition ? query.Where(predicate) : query;
    }

    /// <summary>Orders a <see cref="IQueryable{T}" /> by given columnName and direction.</summary>
    /// <param name="query">Queryable to apply ordering.</param>
    /// <param name="orderString">
    ///     A string representing the orderings to apply.
    ///     <para>
    ///         The format is a comma-separated list of property names. Optionally followed by " desc", other values are
    ///         ignored.
    ///     </para>
    ///     <para>If the property or field is not found, the ordering will be ignored and not added.</para>
    /// </param>
    /// <example>query.OrderBy("Name asc, CreatedDate desc")</example>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IQueryable<TSource> OrderBy<TSource>(this IQueryable<TSource> query, OrderString? orderString)
    {
        return query.OrderBy(orderString, out _);
    }

    /// <summary>
    ///     Gets the maximum <see cref="IHasConcurrencyToken.ConcurrencyToken" />.
    ///     <para>
    ///         The <see cref="IHasConcurrencyToken.ConcurrencyToken" /> will be the last time (Ticks of UTC to not get
    ///         influenced by timezone) this entity was created or updated so it can be used to detect changes.
    ///     </para>
    ///     <para>
    ///         If <typeparamref name="TSource" /> is <see cref="ISoftDelete" />, make sure to disable
    ///         <see cref="Filters.IDatabaseFilterForSoftDelete" /> so deleted entities also lead to another result.
    ///     </para>
    /// </summary>
    /// <param name="query">Queryable to get maximum <see cref="IHasConcurrencyToken.ConcurrencyToken" />.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    public static async Task<long?> GetMaxConcurrencyTokenAsync<TSource>(
        this IQueryable<TSource> query,
        CancellationToken cancellationToken = default)
        where TSource : IHasConcurrencyToken
    {
        try
        {
            return await query.MaxAsync(x => (long?)x.ConcurrencyToken, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            // table contains no elements / fallback (Nullable should catch this)
            return null;
        }
    }

    /// <summary>
    ///     Gets the maximum <see cref="IHasConcurrencyToken.ConcurrencyToken" />.
    ///     <para>
    ///         The <see cref="IHasConcurrencyToken.ConcurrencyToken" /> will be the last time (Ticks of UTC to not get
    ///         influenced by timezone) this entity was created or updated so it can be used to detect changes.
    ///     </para>
    ///     <para>
    ///         If <typeparamref name="TSourceOne" /> or <typeparamref name="TSourceTwo" /> is <see cref="ISoftDelete" />,
    ///         make sure to disable <see cref="Filters.IDatabaseFilterForSoftDelete" /> so deleted entities also lead to
    ///         another result.
    ///     </para>
    ///     <para>
    ///         This unions the two table to get the maximum concurrency token of both tables. For more than two, call max on
    ///         each table
    ///     </para>
    /// </summary>
    /// <param name="query">Queryable to get maximum <see cref="IHasConcurrencyToken.ConcurrencyToken" />.</param>
    /// <param name="additionalQueries">
    ///     Additional queryables to get maximum
    ///     <see cref="IHasConcurrencyToken.ConcurrencyToken" />.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    public static async Task<long?> GetMaxConcurrencyTokenAsync<TSourceOne, TSourceTwo>(
        this IQueryable<TSourceOne> query,
        IReadOnlyList<IQueryable<TSourceTwo>> additionalQueries,
        CancellationToken cancellationToken = default)
        where TSourceOne : IHasConcurrencyToken
        where TSourceTwo : IHasConcurrencyToken
    {
        List<long?> maxValues = new(additionalQueries.Count + 1);
        long? firstMax = await query.GetMaxConcurrencyTokenAsync(cancellationToken);
        maxValues.Add(firstMax);

        foreach (IQueryable<TSourceTwo> q in additionalQueries)
        {
            long? max = await q.GetMaxConcurrencyTokenAsync(cancellationToken);
            maxValues.Add(max);
        }

        return maxValues.Max();
    }

    /// <summary>Orders a <see cref="IQueryable{T}" /> by given columnName and direction.</summary>
    /// <param name="query">Queryable to apply ordering.</param>
    /// <param name="orderString">
    ///     A string representing the orderings to apply.
    ///     <para>
    ///         The format is a comma-separated list of property names. Optionally followed by " desc", other values are
    ///         ignored.
    ///     </para>
    ///     <para>If the property or field is not found, the ordering will be ignored and not added.</para>
    /// </param>
    /// <param name="isOrdered">
    ///     A boolean value indicating whether the returned query is ordered.
    ///     <para>
    ///         Does not tell, if the query is ordered by the given orderString or an order got applied by this method, the
    ///         query could be ordered before this method got called.
    ///     </para>
    /// </param>
    /// <example>query.OrderBy("Name asc, CreatedDate desc", out bool isOrdered)</example>
    public static IQueryable<TSource> OrderBy<TSource>(
        this IQueryable<TSource> query,
        OrderString? orderString,
        out bool isOrdered)
    {
        isOrdered = query.IsOrdered();
        if (string.IsNullOrEmpty(orderString?.Value))
        {
            return query;
        }

        foreach ((string columnName, bool descending) in orderString.Value.Parse())
        {
            if (!query.TryOrderBy(columnName, descending, isOrdered, out IOrderedQueryable<TSource>? newQuery))
            {
                // property or field is not found, continue
                continue;
            }

            query = newQuery;
            isOrdered = true;
        }

        return query;
    }

    /// <summary>Determines if the <see cref="IQueryable{T}" /> is already ordered.</summary>
    /// <typeparam name="T">The type of the elements of source.</typeparam>
    /// <param name="source">The <see cref="IQueryable{T}" /> to check.</param>
    /// <returns><see langword="true" /> if the <see cref="IQueryable{T}" /> is ordered; otherwise, <see langword="false" />.</returns>
    public static bool IsOrdered<T>(this IQueryable<T> source)
    {
        return source.Expression.HasOrderingMethods();
    }

    /// <summary>Orders a <see cref="IQueryable{T}" /> by given columnName and direction.</summary>
    /// <param name="query">Queryable to apply ordering.</param>
    /// <param name="columnName">The name of the property or field to order by.
    ///     <para>If the property or field is not found, the ordering will be ignored and not added.</para>
    /// </param>
    /// <param name="desc">A boolean value indicating whether to order in descending order.</param>
    public static IQueryable<TSource> OrderBy<TSource>(this IQueryable<TSource> query, string columnName, bool desc)
    {
        return query.TryOrderBy(columnName, desc, query.IsOrdered(), out IOrderedQueryable<TSource>? newQuery)
            ? newQuery
            : query;
    }

    /// <summary>Orders a <see cref="IQueryable{T}" /> by given columnName and direction.</summary>
    /// <param name="query">Queryable to apply ordering.</param>
    /// <param name="columnName">The name of the property or field to order by.
    ///     <para>If the property or field is not found, the ordering will be ignored and not added.</para>
    /// </param>
    /// <param name="desc">A boolean value indicating whether to order in descending order.</param>
    public static IOrderedQueryable<TSource> OrderBy<TSource>(
        this IOrderedQueryable<TSource> query,
        string columnName,
        bool desc)
    {
        return query.TryOrderBy(columnName, desc, true, out IOrderedQueryable<TSource>? newQuery) ? newQuery : query;
    }

    /// <summary>Orders a <see cref="IQueryable{T}" /> by given columnName and direction.</summary>
    /// <param name="query">Queryable to apply ordering.</param>
    /// <param name="columnName">The name of the property or field to order by.
    ///     <para>If the property or field is not found, the ordering will be ignored and not added.</para>
    /// </param>
    /// <param name="desc">A boolean value indicating whether to order in descending order.</param>
    /// <param name="thenBy">A boolean value indicating whether to order by the given columnName as a secondary ordering.</param>
    /// <param name="newQuery">The new ordered query.</param>
    private static bool TryOrderBy<TSource>(
        this IQueryable<TSource> query,
        string columnName,
        bool desc,
        bool thenBy,
        [NotNullWhen(true)] out IOrderedQueryable<TSource>? newQuery)
    {
        // determine the method to call based on the ordering type
        string method;
        if (thenBy)
        {
            method = desc ? nameof(Queryable.ThenByDescending) : nameof(Queryable.ThenBy);
        }
        else
        {
            method = desc ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy);
        }

        // get property or field
        ParameterExpression parameter = Expression.Parameter(typeof(TSource), "x");
        MemberExpression selector;

        try
        {
            selector = Expression.PropertyOrField(parameter, columnName);
        }
        catch (ArgumentException)
        {
            // if the property or field is not found, we ignore the ordering
            newQuery = null;
            return false;
        }

        // call the appropriate method
        MethodCallExpression expression = Expression.Call(
            typeof(Queryable),
            method,
            [query.ElementType, selector.Type],
            query.Expression,
            Expression.Quote(Expression.Lambda(selector, parameter)));

        newQuery = (IOrderedQueryable<TSource>)query.Provider.CreateQuery<TSource>(expression);
        return true;
    }
}
