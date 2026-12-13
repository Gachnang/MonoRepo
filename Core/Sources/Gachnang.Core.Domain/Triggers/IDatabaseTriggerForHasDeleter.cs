using Gachnang.Core.Entities;
using Gachnang.Core.Identity;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="IHasDeleter" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set IHasDeletercref="IHasDeleter.DeleterId" /> to <see cref="IAuthenticationState.UserId" /> when soft deleted.
///     </para>
/// </summary>
public interface IDatabaseTriggerForHasDeleter : IDatabaseTrigger;
