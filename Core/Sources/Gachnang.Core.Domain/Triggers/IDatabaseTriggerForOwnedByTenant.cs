using Gachnang.Core.Entities;
using Gachnang.Core.Identity;

namespace Gachnang.Core.Triggers;

/// <summary>
///     Represents a trigger for <see cref="IOwnedByTenant" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, entities get
///         set IOwnedByTenantf="IOwnedByTenant.TenantId" /> to <see cref="IAuthenticationState.TenantId" /> when added.
///     </para>
/// </summary>
public interface IDatabaseTriggerForOwnedByTenant : IDatabaseTrigger;
