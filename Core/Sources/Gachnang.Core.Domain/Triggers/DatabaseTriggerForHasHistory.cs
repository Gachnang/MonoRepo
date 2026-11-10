using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasHistory{TKey}" />.</summary>
internal sealed class DatabaseTriggerForHasHistory : DatabaseTrigger<IDatabaseTriggerForHasHistory>,
    IDatabaseTriggerForHasHistory
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasHistory" /> class.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasHistory(IContextSwitch<IDatabaseTriggerForHasHistory> contextSwitch) : base(
        contextSwitch)
    {
    }
}