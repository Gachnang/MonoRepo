using Gachnang.Core.Entities;
using Gachnang.Core.Identity;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="IOwnedByUser" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set IOwnedByUserref="IOwnedByUser.UserId" /> to <see cref="IAuthenticationState.UserId" /> when added.
///     </para>
/// </summary>
public interface IDatabaseTriggerForOwnedByUser : IDatabaseTrigger;
