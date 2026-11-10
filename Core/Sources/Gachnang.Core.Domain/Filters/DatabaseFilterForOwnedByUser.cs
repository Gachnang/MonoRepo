using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Filters;

/// <summary>Defines a filter for <see cref="IOwnedByUser" /> entities.</summary>
internal sealed class DatabaseFilterForOwnedByUser : DatabaseFilter<IDatabaseFilterForOwnedByUser>,
    IDatabaseFilterForOwnedByUser
{
    /// <summary>Initializes a new instance of <see cref="DatabaseFilterForOwnedByUser" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the filter is enabled.</param>
    public DatabaseFilterForOwnedByUser(IContextSwitch<IDatabaseFilterForOwnedByUser> contextSwitch) : base(
        contextSwitch)
    {
    }
}