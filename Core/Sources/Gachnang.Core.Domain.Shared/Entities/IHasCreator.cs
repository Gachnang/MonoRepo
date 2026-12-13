using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Entities;

/// <summary>Represents entity that may have a creator.</summary>
public interface IHasCreator
{
    /// <summary>Gets or sets identifier of the creator user.
    ///     <para>When set to <see langword="null" /> then it's not created by a user, but by the system.</para>
    /// </summary>
    UserId? CreatorId { get; set; }
}
