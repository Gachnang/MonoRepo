using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Entities;

/// <summary>Represents an entry in the history of an entity with <see cref="IHasHistory{TKey}" />.</summary>
/// <typeparam name="TKey">The type of the identifier of the entity for which this history entry is.</typeparam>
public interface IHistoryEntry<TKey> : IEntity<HistoryId>, IHasCreationTimeAndCreator
    where TKey : struct, IEquatable<TKey>
{
    /// <summary>Gets or sets the identifier of the entity for which this history entry is.</summary>
    TKey EntityId { get; set; }

    /// <summary>
    ///     Gets or sets the trace-part identifier of the activity to identify the history change happen together and
    ///     against logs.
    /// </summary>
    string? TraceId { get; set; }

    /// <summary>
    ///     Gets or sets the span-part identifier of the activity to identify the history change happen together and
    ///     against logs.
    /// </summary>
    string? SpanId { get; set; }

    /// <summary>
    ///     Gets or sets the parent-part identifier of the activity to identify the history change happen together and
    ///     against logs.
    /// </summary>
    string? ParentId { get; set; }

    /// <summary>
    ///     Gets or sets the changed values before the change got applied in JSON-Format.
    ///     <para>
    ///         The new values are stored in the affected entity itself and previous version can be calculated by applied
    ///         this values.
    ///     </para>
    /// </summary>
    string? PreviousValues { get; set; }
}
