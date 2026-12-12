using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Represents a collection of <see cref="IDatabaseTrigger" />s.</summary>
public interface IDatabaseTriggers
{
    /// <summary>The trigger for <see cref="IHasConcurrencyToken" /> entities.</summary>
    IDatabaseTriggerForHasConcurrencyToken HasConcurrencyToken { get; }

    /// <summary>The trigger for <see cref="IHasCreator" /> entities.</summary>
    IDatabaseTriggerForHasCreator HasCreator { get; }

    /// <summary>The trigger for <see cref="IHasDeleter" /> entities.</summary>
    IDatabaseTriggerForHasDeleter HasDeleter { get; }

    /// <summary>The trigger for <see cref="IHasCreationTime" /> entities.</summary>
    IDatabaseTriggerForHasCreationTime HasCreationTime { get; }

    /// <summary>The trigger for <see cref="IHasLastModificationTime" /> entities.</summary>
    IDatabaseTriggerForHasLastModificationTime HasLastModificationTime { get; }

    /// <summary>The trigger for <see cref="IHasLastModifier" /> entities.</summary>
    IDatabaseTriggerForHasLastModifier HasLastModifier { get; }

    /// <summary>The trigger for <see cref="IOwnedByTenant" /> entities.</summary>
    IDatabaseTriggerForOwnedByTenant OwnedByTenant { get; }

    /// <summary>The trigger for <see cref="IOwnedByUser" /> entities.</summary>
    IDatabaseTriggerForOwnedByUser OwnedByUser { get; }

    /// <summary>The trigger for <see cref="ISoftDelete" /> and <see cref="IHasDeletionTime" />.</summary>
    IDatabaseTriggerForSoftDelete SoftDelete { get; }

    /// <summary>The trigger for <see cref="IHasHistory{TKey}" />.</summary>
    IDatabaseTriggerForHasHistory HasHistory { get; }
}
