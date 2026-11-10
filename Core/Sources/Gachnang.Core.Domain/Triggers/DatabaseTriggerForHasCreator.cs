using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasCreator" /> entities.</summary>
internal sealed class DatabaseTriggerForHasCreator : DatabaseTrigger<IDatabaseTriggerForHasCreator>,
    IDatabaseTriggerForHasCreator
{
    /// <summary>Creates a new instance of <see cref="DatabaseTriggerForHasCreator" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasCreator(IContextSwitch<IDatabaseTriggerForHasCreator> contextSwitch) : base(
        contextSwitch)
    {
    }
}