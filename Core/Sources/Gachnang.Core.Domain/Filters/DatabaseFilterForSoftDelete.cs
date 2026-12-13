using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Filters;

/// <summary>Defines a filter for <see cref="ISoftDelete" /> entities.</summary>
internal sealed class DatabaseFilterForSoftDelete : DatabaseFilter<IDatabaseFilterForSoftDelete>,
    IDatabaseFilterForSoftDelete
{
    /// <summary>Initializes a new instance of <see cref="DatabaseFilterForSoftDelete" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the filter is enabled.</param>
    public DatabaseFilterForSoftDelete(IContextSwitch<IDatabaseFilterForSoftDelete> contextSwitch) :
        base(contextSwitch) { }
}
