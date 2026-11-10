using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasCreationTime" /> entities.</summary>
internal sealed class DatabaseTriggerForHasCreationTime : DatabaseTrigger<IDatabaseTriggerForHasCreationTime>,
    IDatabaseTriggerForHasCreationTime
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasCreationTime" /> class.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasCreationTime(IContextSwitch<IDatabaseTriggerForHasCreationTime> contextSwitch) : base(
        contextSwitch)
    {
    }
}