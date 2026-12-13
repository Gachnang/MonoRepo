namespace Gachnang.Core.Entities;

/// <summary>
///     Represents an entity with history information.
///     <para>
///         Is used as a marker interface to identify entities that have history information in form of
///         <see cref="IHistoryEntry{TKey}" />.
///     </para>
/// </summary>
public interface IHasHistory<TKey> : IEntity<TKey>
    where TKey : struct, IEquatable<TKey>;
