using Gachnang.Core.Entities;

namespace Gachnang.Core.Filters;

/// <summary>
///     Represents a filter for <see cref="ISoftDelete" /> entities.
///     <para>
///         When <see cref="Gachnang.Core.Context.IContextSwitch.IsEnabled" /> is <see langword="true" />, only entities
///         with ISoftDeletecref="ISoftDelete.IsDeleted" /> set to <see langword="false" /> will be returned from the
///         database.
///     </para>
/// </summary>
public interface IDatabaseFilterForSoftDelete : IDatabaseFilter;
