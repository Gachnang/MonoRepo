using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="IHasCreationTime" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set IHasCreationTime"IHasCreationTime.CreationTime" /> to current time when added.
///     </para>
/// </summary>
public interface IDatabaseTriggerForHasCreationTime : IDatabaseTrigger;
