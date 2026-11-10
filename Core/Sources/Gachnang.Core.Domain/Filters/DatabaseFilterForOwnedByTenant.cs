using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Filters;

/// <summary>Defines a filter for <see cref="IOwnedByTenant" /> entities.</summary>
internal sealed class DatabaseFilterForOwnedByTenant : DatabaseFilter<IDatabaseFilterForOwnedByTenant>,
    IDatabaseFilterForOwnedByTenant
{
    /// <summary>Initializes a new instance of <see cref="DatabaseFilterForOwnedByTenant" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the filter is enabled.</param>
    public DatabaseFilterForOwnedByTenant(IContextSwitch<IDatabaseFilterForOwnedByTenant> contextSwitch) : base(
        contextSwitch)
    {
    }
}