namespace Gachnang.Core.Triggers;

/// <summary>Represents a collection of <see cref="IDatabaseTrigger" />s.</summary>
public class DatabaseTriggers : IDatabaseTriggers
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggers" /> class.</summary>
    /// <param name="hasConcurrencyToken">The trigger for <see cref="Gachnang.Core.Entities.IHasConcurrencyToken" />.</param>
    /// <param name="hasCreator">The trigger for <see cref="Gachnang.Core.Entities.IHasCreator" />.</param>
    /// <param name="hasDeleter">The trigger for <see cref="Gachnang.Core.Entities.IHasDeleter" />.</param>
    /// <param name="hasCreationTime">The trigger for <see cref="Gachnang.Core.Entities.IHasCreationTime" />.</param>
    /// <param name="hasLastModificationTime">The trigger for <see cref="Gachnang.Core.Entities.IHasLastModificationTime" />.</param>
    /// <param name="hasLastModifier">The trigger for <see cref="Gachnang.Core.Entities.IHasLastModifier" />.</param>
    /// <param name="ownedByTenant">The trigger for <see cref="Gachnang.Core.Entities.IOwnedByTenant" />.</param>
    /// <param name="ownedByUser">The trigger for <see cref="Gachnang.Core.Entities.IOwnedByUser" />.</param>
    /// <param name="softDelete">The trigger for <see cref="Gachnang.Core.Entities.ISoftDelete" />.</param>
    /// <param name="hasHistory">The trigger for <see cref="Gachnang.Core.Entities.IHasHistory{TKey}" />.</param>
    public DatabaseTriggers(
        IDatabaseTriggerForHasConcurrencyToken hasConcurrencyToken,
        IDatabaseTriggerForHasCreator hasCreator,
        IDatabaseTriggerForHasDeleter hasDeleter,
        IDatabaseTriggerForHasCreationTime hasCreationTime,
        IDatabaseTriggerForHasLastModificationTime hasLastModificationTime,
        IDatabaseTriggerForHasLastModifier hasLastModifier,
        IDatabaseTriggerForOwnedByTenant ownedByTenant,
        IDatabaseTriggerForOwnedByUser ownedByUser,
        IDatabaseTriggerForSoftDelete softDelete,
        IDatabaseTriggerForHasHistory hasHistory)
    {
        HasConcurrencyToken = hasConcurrencyToken;
        HasCreator = hasCreator;
        HasDeleter = hasDeleter;
        HasCreationTime = hasCreationTime;
        HasLastModificationTime = hasLastModificationTime;
        HasLastModifier = hasLastModifier;
        OwnedByTenant = ownedByTenant;
        OwnedByUser = ownedByUser;
        SoftDelete = softDelete;
        HasHistory = hasHistory;
    }

    /// <inheritdoc />
    public IDatabaseTriggerForHasConcurrencyToken HasConcurrencyToken { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForHasCreator HasCreator { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForHasDeleter HasDeleter { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForHasCreationTime HasCreationTime { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForHasLastModificationTime HasLastModificationTime { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForHasLastModifier HasLastModifier { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForOwnedByTenant OwnedByTenant { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForOwnedByUser OwnedByUser { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForSoftDelete SoftDelete { get; }

    /// <inheritdoc />
    public IDatabaseTriggerForHasHistory HasHistory { get; }
}
