namespace Gachnang.Core.Entities;

/// <summary>Represents entity with concurrency check.</summary>
public interface IHasConcurrencyToken
{
    /// <summary>
    ///     Gets or sets ConcurrencyToken for concurrency check.
    ///     <para>
    ///         Optimistic concurrency checks are used to prevent two users from updating the same entity simultaneously.
    ///         Will be the last time (Ticks of UTC to not get influenced by timezone) this entity was created or updated so it
    ///         can also be used to detect changes.
    ///     </para>
    /// </summary>
    long ConcurrencyToken { get; set; }
}
