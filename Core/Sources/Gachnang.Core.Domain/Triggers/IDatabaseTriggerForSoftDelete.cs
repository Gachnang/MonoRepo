using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="ISoftDelete" /> and <see cref="IHasDeletionTime" />.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set ISoftDeletecref="ISoftDelete.IsDeleted" /> to <see langword="true" /> when deleted and only get hard
///         deleted, when <see cref="IHasDeletionTime.DeletionTime" /> is already set to <see langword="true" /> when it
///         gets deleted.
///     </para>
/// </summary>
public interface IDatabaseTriggerForSoftDelete : IDatabaseTrigger;
