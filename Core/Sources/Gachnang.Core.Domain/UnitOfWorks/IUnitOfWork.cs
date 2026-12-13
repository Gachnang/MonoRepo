// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library Public API

using Gachnang.Core.Caching;
using Gachnang.Core.Filters;
using Gachnang.Core.Triggers;

namespace Gachnang.Core.UnitOfWorks;

/// <summary>Represents a unit of work to save changes in a transactional way.</summary>
/// <typeparam name="TDatabaseFilters">The type of the database filters in case they get extended.</typeparam>
/// <typeparam name="TDatabaseTriggers">The type of the database triggers in case they get extended.</typeparam>
public interface IUnitOfWork<out TDatabaseFilters, out TDatabaseTriggers>
    where TDatabaseFilters : class, IDatabaseFilters
    where TDatabaseTriggers : class, IDatabaseTriggers
{
    /// <summary>The database filters.
    ///     <para>Allows easy access to defined database filters.</para>
    /// </summary>
    TDatabaseFilters DatabaseFilters { get; }

    /// <summary>The database triggers.
    ///     <para>Allows easy access to defined database triggers.</para>
    /// </summary>
    TDatabaseTriggers DatabaseTriggers { get; }

    /// <summary>
    ///     The cache whose writes are buffered while this unit of work is open.
    ///     <para>
    ///         Buffered writes are applied to the real cache only once <see cref="CommitAsync" /> committed the database,
    ///         and a rollback discards them. The cache does not share the database transaction: the flush runs after the
    ///         commit and is not atomic with it, and a failing flush is logged instead of thrown, which leaves the affected
    ///         entries stale until they expire on their own.
    ///     </para>
    ///     <para>
    ///         A buffered write of a key is already visible to reads of that key; a buffered tag removal only shadows the
    ///         keys written through this property, never the entries the underlying cache already stored before this unit of
    ///         work began.
    ///     </para>
    /// </summary>
    ICache Cache { get; }

    /// <summary>
    ///     Commits the unit of work and finishes it.
    ///     <para><see cref="BeginAsync" /> must be called before this method is called.</para>
    ///     <para>
    ///         Must be called to apply changes, otherwise changes are rolled back when the result of
    ///         <see cref="BeginAsync" /> is disposed.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">Transaction is not open.</exception>
    /// <exception cref="ObjectDisposedException">The unit of work has been disposed.</exception>
    /// <exception cref="OperationCanceledException">If the <see cref="CancellationToken" /> is canceled.</exception>
    Task CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Rolls back the unit of work and finishes it.
    ///     <para><see cref="BeginAsync" /> must be called before this method is called.</para>
    ///     <para>
    ///         No explicit call is needed, when no <see cref="CommitAsync(CancellationToken)" /> is called, the unit of work
    ///         is automatically rolled back.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">Transaction is not open.</exception>
    /// <exception cref="ObjectDisposedException">The unit of work has been disposed.</exception>
    /// <exception cref="OperationCanceledException">If the <see cref="CancellationToken" /> is canceled.</exception>
    Task RollbackAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Begins the unit of work transaction.
    ///     <para>
    ///         The unit of work is transactional, in which case all changes are rolled back when
    ///         <see cref="CommitAsync(CancellationToken)" /> is not called. Must be called before any changes are made to the
    ///         <see cref="Repositories.IRepository{TEntity}" />.
    ///     </para>
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="InvalidOperationException">Transaction is already open or there are pending changes on repositories.</exception>
    /// <exception cref="ObjectDisposedException">The unit of work has been disposed.</exception>
    /// <exception cref="OperationCanceledException">If the <see cref="CancellationToken" /> is canceled.</exception>
    Task<IAsyncDisposable> BeginAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a function to be executed after the successful commit of the unit of work.
    ///     <para>The function will only be called once and then removed.</para>
    /// </summary>
    /// <param name="func">The function to be executed after the commit.</param>
    void AfterCommit(Func<CancellationToken, Task> func);

    /// <summary>Adds a function to be executed after the rollback of the unit of work.
    ///     <para>The function will only be called once and then removed.</para>
    /// </summary>
    /// <param name="func">The function to be executed after the rollback.</param>
    void AfterRollback(Func<CancellationToken, Task> func);
}

/// <summary>Represents a unit of work to save changes in a transactional way.</summary>
public interface IUnitOfWork : IUnitOfWork<IDatabaseFilters, IDatabaseTriggers>;
