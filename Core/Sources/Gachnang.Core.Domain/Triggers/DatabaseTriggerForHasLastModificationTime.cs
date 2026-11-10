using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasLastModificationTime" /> entities.</summary>
internal sealed class DatabaseTriggerForHasLastModificationTime :
    DatabaseTrigger<IDatabaseTriggerForHasLastModificationTime>, IDatabaseTriggerForHasLastModificationTime
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasLastModificationTime" /> class.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasLastModificationTime(
        IContextSwitch<IDatabaseTriggerForHasLastModificationTime> contextSwitch) : base(contextSwitch)
    {
    }
}