namespace Gachnang.Core.UnitOfWorks;

/// <summary>Represents the state of the unit of work.</summary>
public enum UnitOfWorkState : byte
{
    /// <summary>
    ///     The unit of work is closed or has not begun.
    ///     <para>
    ///         Initial state of the unit of work and marks that
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.BeginAsync(CancellationToken)" /> has not been
    ///         called yet or its result has been disposed.
    ///     </para>
    /// </summary>
    Closed = 1,

    /// <summary>
    ///     The unit of work is open.
    ///     <para>
    ///         Marks that <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.BeginAsync(CancellationToken)" /> has
    ///         been called while state was <see cref="Closed" />, but
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> or
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.RollbackAsync(CancellationToken)" /> has not been
    ///         called yet.
    ///     </para>
    /// </summary>
    Open = 2,

    /// <summary>
    ///     The unit of work is committed.
    ///     <para>
    ///         Marks that <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.CommitAsync(CancellationToken)" /> has
    ///         been called while state was <see cref="Open" /> and the changes have been committed. Result of
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.BeginAsync(CancellationToken)" /> must be disposed
    ///         to finish the transaction and start a new one.
    ///     </para>
    /// </summary>
    Committed = 3,

    /// <summary>
    ///     The unit of work is rolled back.
    ///     <para>
    ///         Marks that <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.RollbackAsync(CancellationToken)" />
    ///         has been called while state was <see cref="Open" /> and the changes have been rolled back. Result of
    ///         <see cref="IUnitOfWork{TDatabaseFilters, TDatabaseTriggers}.BeginAsync(CancellationToken)" /> must be disposed
    ///         to finish the transaction and start a new one.
    ///     </para>
    /// </summary>
    RolledBack = 4,

    /// <summary>The unit of work is disposed.</summary>
    Disposed = 5,
}
