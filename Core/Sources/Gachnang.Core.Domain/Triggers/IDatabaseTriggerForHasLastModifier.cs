using Gachnang.Core.Entities;
using Gachnang.Core.Identity;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="IHasLastModifier" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set IHasLastModifier"IHasLastModifier.LastModifierId" /> to <see cref="IAuthenticationState.UserId" /> when
///         updated.
///     </para>
/// </summary>
public interface IDatabaseTriggerForHasLastModifier : IDatabaseTrigger;
