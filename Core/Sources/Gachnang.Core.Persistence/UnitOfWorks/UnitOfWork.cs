using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Gachnang.Core.Caching;
using Gachnang.Core.Disposables;
using Gachnang.Core.Filters;
using Gachnang.Core.Problems;
using Gachnang.Core.Triggers;

// ReSharper disable VirtualMemberNeverOverridden.Global Reason: Core-Library
// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library

namespace Gachnang.Core.UnitOfWorks;

/// <summary>
///     Defines a unit of work.
///     <para>You should use this class to save changes in a transactional way.</para>
///     <para>
///         The unit of work is not thread-safe and should not be used concurrently like EF and DbContext. There is no
///         guard to prevent this.
///     </para>
/// </summary>
/// <typeparam name="TDbContext">The type of the database context.</typeparam>
/// <typeparam name="TDatabaseFilters">The type of the database filters in case they get extended.</typeparam>
/// <typeparam name="TDatabaseTriggers">The type of the database triggers in case they get extended.</typeparam>
public abstract class
    UnitOfWork<TDbContext, TDatabaseFilters, TDatabaseTriggers> : IUnitOfWork<TDatabaseFilters, TDatabaseTriggers>,
    IDisposable
    where TDbContext : DbContext
    where TDatabaseFilters : class, IDatabaseFilters
    where TDatabaseTriggers : class, IDatabaseTriggers
{
    private readonly List<Func<CancellationToken, Task>> _afterCommitFunctions = [];
    private readonly List<Func<CancellationToken, Task>> _afterRollbackFunctions = [];
    private readonly ICacheTransaction _cache;

    /// <summary>Represents the strategy used for executing operations. It defines how commands are processed and executed.
    ///     <para>Is set (<b>not</b> <see langword="null" />) when <see cref="State" /> is <see cref="UnitOfWorkState.Open" />.</para>
    /// </summary>
    internal IExecutionStrategy? ExecutionStrategy;

    /// <summary>
    ///     Initializes a new instance of the <see cref="UnitOfWork{TDbContext, TDatabaseFilters, TDatabaseTriggers}" />
    ///     class.
    /// </summary>
    protected UnitOfWork(
        TDbContext dbContext,
        TDatabaseFilters databaseFilters,
        TDatabaseTriggers databaseTriggers,
        ICacheTransaction cache,
        ILoggerFactory loggerFactory)
    {
        DbContext = dbContext;
        DatabaseFilters = databaseFilters;
        DatabaseTriggers = databaseTriggers;
        _cache = cache;
        LoggerFactory = loggerFactory;
        Logger = LoggerFactory.CreateLogger(GetType());
    }

    /// <summary>Gets the state of the unit of work.</summary>
    public UnitOfWorkState State { get; private set; } = UnitOfWorkState.Closed;

    /// <summary>Gets the logger factory to create loggers for repositories.</summary>
    protected ILoggerFactory LoggerFactory { get; }

    /// <summary>Gets the logger.</summary>
    protected ILogger Logger { get; }

    /// <summary>Gets the database context.</summary>
    protected TDbContext DbContext { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public TDatabaseFilters DatabaseFilters { get; }

    /// <inheritdoc />
    public TDatabaseTriggers DatabaseTriggers { get; }

    /// <inheritdoc />
    public ICache Cache => _cache;

    /// <inheritdoc />
    /// <exception cref="ProblemException">
    ///     Wraps a concurrency conflict of the underlying database failure as a
    ///     <see cref="ConcurrencyProblem" />.
    /// </exception>
    /// <exception cref="DbUpdateException">
    ///     Every other database failure, e.g. a constraint violation or a deadlock, propagates
    ///     unchanged.
    /// </exception>
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfNotOpen();
        cancellationToken.ThrowIfCancellationRequested();

        Logger.LogTrace("UnitOfWork will be committed");

        try
        {
            await ExecutionStrategy!.ExecuteAsync(
                DbContext,
                static (db, ct) => db.SaveChangesAsync(ct),
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException dbUpdateConcurrencyException)
        {
            // throw a known problem exception so it can be handled correctly by the caller who don't knew EF
            throw new ProblemException(ConcurrencyProblem.Instance, dbUpdateConcurrencyException);
        }

        State = UnitOfWorkState.Committed;
        ExecutionStrategy = null;

        try
        {
            await _cache.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            // the database is already committed and cannot be rolled back anymore, so a failing cache flush must not
            // fail the unit of work; it stays stale until the entry expires on its own
            Logger.LogError(
                ex,
                "An error occurred while saving the cache changes. The database is already committed, cached entries stay stale until they expire.");
        }

        // execute after commit functions
        _afterRollbackFunctions.Clear();
        foreach (Func<CancellationToken, Task> function in _afterCommitFunctions)
        {
            try
            {
                await function.Invoke(CancellationToken.None);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred while executing after commit function.");
            }
        }

        _afterCommitFunctions.Clear();
        Logger.LogTrace("UnitOfWork has been committed");
    }

    /// <inheritdoc />
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ThrowIfNotOpen();
        cancellationToken.ThrowIfCancellationRequested();

        await RollbackImplAsync();
    }

    /// <inheritdoc />
    public Task<IAsyncDisposable> BeginAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();

        if (State == UnitOfWorkState.Open)
        {
            throw new InvalidOperationException(
                "The unit of work has already begun and is already open. Dispose the result of this method you called earlier.");
        }

        if (DbContext.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "There are pending changes in the repositories. Please save or discard them before beginning a new transaction.");
        }

        _cache.Begin();
        State = UnitOfWorkState.Open;
        ExecutionStrategy = DbContext.Database.CreateExecutionStrategy();

        Logger.LogTrace("UnitOfWork began");
        return Task.FromResult<IAsyncDisposable>(
            new AsyncDisposeAction<UnitOfWork<TDbContext, TDatabaseFilters, TDatabaseTriggers>>(
                t => t.OnDisposeAsync(),
                this));
    }

    /// <inheritdoc />
    public void AfterCommit(Func<CancellationToken, Task> func)
    {
        _afterCommitFunctions.Add(func);
    }

    /// <inheritdoc />
    public void AfterRollback(Func<CancellationToken, Task> func)
    {
        _afterRollbackFunctions.Add(func);
    }

    private async Task RollbackImplAsync()
    {
        State = UnitOfWorkState.RolledBack;
        ExecutionStrategy = null;

        _cache.Rollback();
        DbContext.ChangeTracker.Clear();
        Logger.LogTrace("Transaction has been rolled back");

        // execute after rollback functions
        _afterCommitFunctions.Clear();
        foreach (Func<CancellationToken, Task> function in _afterRollbackFunctions)
        {
            try
            {
                await function.Invoke(CancellationToken.None);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "An error occurred while executing after rollback function.");
            }
        }

        _afterRollbackFunctions.Clear();
    }

    /// <summary>
    ///     Releases resources used by the object, setting its state to disposed. It conditionally disposes of managed
    ///     resources if specified.
    /// </summary>
    /// <param name="disposing">Indicates whether to release both managed and unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            // when disposed while still open, the buffered changes must not leak into the next scope
            _cache.Rollback();
            State = UnitOfWorkState.Disposed;
        }
    }

    /// <summary>This method is called when the result of <see cref="BeginAsync" /> is disposed.</summary>
    private async ValueTask OnDisposeAsync()
    {
        ThrowIfDisposed();

        // don't roll back if already committed or rolled back
        if (State == UnitOfWorkState.Open)
        {
            await RollbackImplAsync();
        }

        State = UnitOfWorkState.Closed;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(State == UnitOfWorkState.Disposed, this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfNotOpen()
    {
        if (State != UnitOfWorkState.Open)
        {
            throw new InvalidOperationException(
                "The unit of work is not open, maybe it got already committed or rolled back. Call BeginAsync before calling this method.");
        }
    }
}

/// <summary>Defines a unit of work.
///     <para>You should use this class to save changes in a transactional way.</para>
/// </summary>
/// <typeparam name="TDbContext">The type of the database context.</typeparam>
public abstract class UnitOfWork<TDbContext> : UnitOfWork<TDbContext, IDatabaseFilters, IDatabaseTriggers>, IUnitOfWork
    where TDbContext : DbContext
{
    /// <inheritdoc />
    protected UnitOfWork(
        TDbContext dbContext,
        IDatabaseFilters databaseFilters,
        IDatabaseTriggers databaseTriggers,
        ICacheTransaction cache,
        ILoggerFactory loggerFactory) : base(dbContext, databaseFilters, databaseTriggers, cache, loggerFactory)
    {
    }
}
