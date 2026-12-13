namespace Gachnang.Core.Entities;

/// <summary>
///     Represents entity that may have a deletion time. It also makes the class soft delete (see
///     <see cref="ISoftDelete" />).
/// </summary>
public interface IHasDeletionTime : ISoftDelete
{
    /// <summary>
    ///     Gets or sets the deletion time.
    ///     <para>
    ///         The value to determine if an entity is deleted or not is <see cref="ISoftDelete.IsDeleted" />. <br /> This
    ///         value is only for audit purposes and can be used to determine when an entity was deleted, however, it does not
    ///         have any effect on the deletion process and does not mean the entity is actually deleted when set. <br />
    ///         Reason is performance optimization since checking for a <see langword="bool" /> is faster than checking if a
    ///         <see cref="DateTimeOffset" /> is before current dateTime.
    ///     </para>
    /// </summary>
    DateTimeOffset? DeletionTime { get; set; }
}
