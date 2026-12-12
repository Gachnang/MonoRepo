using Gachnang.Core.Entities;
using Gachnang.Core.Identity;

namespace Gachnang.Core.Filters;

/// <summary>
///     Represents a filter for <see cref="IOwnedByTenant" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, only entities
///         with IOwnedByTenantf="IOwnedByTenant.TenantId" /> equals to <see cref="IAuthenticationState.TenantId" /> will
///         be returned from the database.
///     </para>
/// </summary>
public interface IDatabaseFilterForOwnedByTenant : IDatabaseFilter;
