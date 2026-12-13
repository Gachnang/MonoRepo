using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Entities;

/// <summary>Represents entity which is owned by a user.
///     <para>Only the user who has created this entity can select, update or delete it.</para>
/// </summary>
public interface IOwnedByUser
{
    /// <summary>Gets or sets the identifier of the user who owns this entity.</summary>
    UserId? UserId { get; set; }
}
