using Gachnang.Core.Entities;
using Gachnang.Core.Identity;

namespace Gachnang.Core.Filters;

/// <summary>
///     Represents a filter for <see cref="IOwnedByUser" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, only entities
///         with IOwnedByUserref="IOwnedByUser.UserId" /> equals to <see cref="IAuthenticationState.UserId" /> will be
///         returned from the database.
///     </para>
/// </summary>
public interface IDatabaseFilterForOwnedByUser : IDatabaseFilter;
