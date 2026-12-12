namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="Gachnang.Core.Entities.IHasConcurrencyToken" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set <see cref="Gachnang.Core.Entities.IHasConcurrencyToken.ConcurrencyToken" /> to a new value when inserted or
///         added.
///     </para>
/// </summary>
public interface IDatabaseTriggerForHasConcurrencyToken : IDatabaseTrigger;
