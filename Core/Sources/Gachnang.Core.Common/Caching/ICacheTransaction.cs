namespace Gachnang.Core.Caching;

/// <summary>
///     Extends <see cref="ICache" /> with transactional control.
///     <para>
///         While the transaction is open, write operations are buffered and only applied to the underlying cache when
///         <see cref="SaveChangesAsync" /> is called. Reads already observe buffered writes (read-your-writes).
///     </para>
///     <para>This interface is meant to be used only by the unit of work which owns the transaction.</para>
///     <para>
///         One instance is shared per dependency injection scope, not created per unit of work: every unit of work
///         resolved in that scope uses the same instance and therefore the same buffer.
///     </para>
/// </summary>
public interface ICacheTransaction : ICache
{
    /// <summary>Gets a value indicating whether the cache transaction is currently open and therefore buffering writes.</summary>
    bool IsOpen { get; }

    /// <summary>Begins buffering write operations until <see cref="SaveChangesAsync" /> or <see cref="Rollback" /> is called.</summary>
    /// <exception cref="InvalidOperationException">The transaction is already open.</exception>
    void Begin();

    /// <summary>Discards all buffered write operations and closes the transaction.</summary>
    void Rollback();

    /// <summary>
    ///     Closes the transaction first and only then applies all buffered write operations, in the order they were
    ///     issued, to the underlying cache. A write issued while the flush runs is already applied directly instead of being
    ///     buffered.
    ///     <para>Without an open transaction there is nothing to save and this method does nothing.</para>
    /// </summary>
    /// <param name="cancellationToken">
    ///     The <see cref="CancellationToken" /> used to propagate notifications that the operation
    ///     should be canceled.
    /// </param>
    ValueTask SaveChangesAsync(CancellationToken cancellationToken = default);
}
