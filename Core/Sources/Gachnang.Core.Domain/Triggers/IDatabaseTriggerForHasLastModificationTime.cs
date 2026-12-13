using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="IHasLastModificationTime" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set IHasLastModificationTimetModificationTime.LastModificationTime" /> to current time when updated.
///     </para>
/// </summary>
public interface IDatabaseTriggerForHasLastModificationTime : IDatabaseTrigger;
