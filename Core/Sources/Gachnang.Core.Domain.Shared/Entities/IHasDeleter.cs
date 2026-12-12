using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Entities;

/// <summary>Represents entity that may have a deleter.</summary>
public interface IHasDeleter : ISoftDelete
{
    /// <summary>
    ///     Gets or sets identifier of the deleter user.
    ///     <para>
    ///         The value to determine if an entity is deleted or not is <see cref="ISoftDelete.IsDeleted" />. <br /> This
    ///         value is only for audit purposes and can be used to determine who deleted this entity, however, it does not
    ///         have any effect on the deletion process and does not mean the entity is actually deleted when set.
    ///     </para>
    /// </summary>
    UserId? DeleterId { get; set; }
}
